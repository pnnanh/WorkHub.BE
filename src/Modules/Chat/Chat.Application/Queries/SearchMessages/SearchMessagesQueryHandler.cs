using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.SearchMessages;

internal sealed class SearchMessagesQueryHandler : IQueryHandler<SearchMessagesQuery, Result<SearchMessagesResult>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public SearchMessagesQueryHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<Result<SearchMessagesResult>> Handle(SearchMessagesQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<SearchMessagesResult>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var room = await _chatRoomRepository.GetByIdAsync(
            Chat.Domain.Aggregates.ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result<SearchMessagesResult>.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result<SearchMessagesResult>.Failure(Error.Forbidden(ErrorCodes.ChatRoomNotMember, "User is not a member of this room"));

        var (messages, totalCount) = await _messageRepository.SearchAsync(
            request.RoomId,
            request.SearchTerm,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var senderIds = messages
            .Select(m => m.SenderId)
            .Distinct()
            .ToList();

        var userLookupTasks = senderIds.ToDictionary(
            senderId => senderId,
            senderId => _userIdentityIntegrationService.GetByIdAsync(senderId, cancellationToken));

        await Task.WhenAll(userLookupTasks.Values);

        var usersById = userLookupTasks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Result);

        var messageDtos = messages
            .Select(m =>
            {
                usersById.TryGetValue(m.SenderId, out var user);
                return new SearchMessageDto(
                    m.Id.Value,
                    m.SenderId,
                    FormatDisplayName(user),
                    m.Content.Value,
                    m.SentAt);
            })
            .ToList();

        return Result<SearchMessagesResult>.Success(new SearchMessagesResult(
            messageDtos,
            totalCount,
            request.PageNumber,
            request.PageSize
        ));
    }

    private static string FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null)
            return "Unknown";

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }
}

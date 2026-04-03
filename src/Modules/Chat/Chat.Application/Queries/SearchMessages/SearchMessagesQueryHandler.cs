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

    public SearchMessagesQueryHandler(
        IChatRoomRepository chatRoomRepository,
        IMessageRepository messageRepository,
        ICurrentUserService currentUserService)
    {
        _chatRoomRepository = chatRoomRepository;
        _messageRepository = messageRepository;
        _currentUserService = currentUserService;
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

        var messageDtos = messages.Select(m => new SearchMessageDto(
            m.Id.Value,
            m.SenderId,
            "Unknown", // Sender name would be populated via join with Users module in a real implementation
            m.Content.Value,
            m.SentAt
        )).ToList();

        return Result<SearchMessagesResult>.Success(new SearchMessagesResult(
            messageDtos,
            totalCount,
            request.PageNumber,
            request.PageSize
        ));
    }
}

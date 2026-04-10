using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetRoomMembers;

internal sealed class GetRoomMembersQueryHandler : IQueryHandler<GetRoomMembersQuery, Result<List<RoomMemberDto>>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public GetRoomMembersQueryHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<Result<List<RoomMemberDto>>> Handle(GetRoomMembersQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<RoomMemberDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var room = await _chatRoomRepository.GetByIdAsync(
            Chat.Domain.Aggregates.ChatRoomId.From(request.RoomId),
            cancellationToken);

        if (room is null)
            return Result<List<RoomMemberDto>>.Failure(Error.NotFound(ErrorCodes.ChatRoomNotFound, "Chat room not found"));

        if (!room.IsMember(currentUserId))
            return Result<List<RoomMemberDto>>.Failure(Error.Forbidden(ErrorCodes.ChatRoomNotMember, "User is not a member of this room"));

        var memberUserIds = room.Members
            .Select(m => m.UserId)
            .Distinct()
            .ToList();

        var userLookupTasks = memberUserIds.ToDictionary(
            userId => userId,
            userId => _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken));

        await Task.WhenAll(userLookupTasks.Values);

        var usersById = userLookupTasks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Result);

        var members = room.Members
            .Select(m =>
            {
                usersById.TryGetValue(m.UserId, out var user);
                return new RoomMemberDto(
                    m.UserId,
                    FormatDisplayName(user),
                    user?.Email,
                    m.Role,
                    m.JoinedAt);
            })
            .ToList();

        return Result<List<RoomMemberDto>>.Success(members);
    }

    private static string? FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null)
            return null;

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }
}

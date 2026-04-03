using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Chat.Application.Queries.GetRoomMembers;

internal sealed class GetRoomMembersQueryHandler : IQueryHandler<GetRoomMembersQuery, Result<List<RoomMemberDto>>>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetRoomMembersQueryHandler(
        IChatRoomRepository chatRoomRepository,
        ICurrentUserService currentUserService)
    {
        _chatRoomRepository = chatRoomRepository;
        _currentUserService = currentUserService;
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

        var members = room.Members.Select(m => new RoomMemberDto(
            m.UserId,
            null, // Would be populated via join with Users module
            null,
            m.Role,
            m.JoinedAt
        )).ToList();

        return Result<List<RoomMemberDto>>.Success(members);
    }
}

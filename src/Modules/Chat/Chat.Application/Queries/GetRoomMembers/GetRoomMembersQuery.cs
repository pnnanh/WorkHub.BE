using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Queries.GetRoomMembers;

public sealed record GetRoomMembersQuery(Guid RoomId) : IQuery<Result<List<RoomMemberDto>>>;

public sealed record RoomMemberDto(
    Guid UserId,
    string? UserName,
    string? Email,
    RoomMemberRole Role,
    DateTime JoinedAt
);

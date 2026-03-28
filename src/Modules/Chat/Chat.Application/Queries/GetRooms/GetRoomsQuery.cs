using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Queries.GetRooms;

public sealed record ChatRoomDto(
    Guid Id,
    string? Name,
    ChatRoomType Type,
    Guid CreatorId,
    int MemberCount,
    DateTime CreatedAt);

public sealed record GetRoomsQuery : IQuery<Result<List<ChatRoomDto>>>;

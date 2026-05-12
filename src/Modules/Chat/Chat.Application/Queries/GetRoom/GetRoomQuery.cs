using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Chat.Application.Queries.GetRooms;

namespace Chat.Application.Queries.GetRoom;

public sealed record GetRoomQuery(Guid RoomId) : IQuery<Result<ChatRoomDto>>;

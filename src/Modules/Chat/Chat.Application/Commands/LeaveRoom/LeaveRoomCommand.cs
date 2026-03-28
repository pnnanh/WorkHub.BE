using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.LeaveRoom;

public sealed record LeaveRoomCommand(
    Guid RoomId) : ICommand<Result>;

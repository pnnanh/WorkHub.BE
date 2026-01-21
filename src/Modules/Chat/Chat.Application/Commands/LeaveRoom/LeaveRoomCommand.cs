using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.LeaveRoom;

public sealed record LeaveRoomCommand(
    Guid RoomId) : ICommand<Result>;

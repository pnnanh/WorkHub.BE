using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.UpdateRoom;

public sealed record UpdateRoomCommand(
    Guid RoomId,
    string? Name
) : ICommand<Result>;

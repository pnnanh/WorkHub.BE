using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.UpdateRoom;

public sealed record UpdateRoomCommand(
    Guid RoomId,
    string? Name
) : ICommand<Result>;

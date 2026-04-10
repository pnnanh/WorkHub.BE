using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.DeleteRoom;

public sealed record DeleteRoomCommand(Guid RoomId) : ICommand<Result>;

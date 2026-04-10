using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.UnmuteRoom;

public sealed record UnmuteRoomCommand(Guid RoomId) : ICommand<Result>;

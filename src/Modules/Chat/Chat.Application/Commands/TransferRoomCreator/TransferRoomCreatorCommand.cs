using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.TransferRoomCreator;

public sealed record TransferRoomCreatorCommand(
    Guid RoomId,
    Guid NewCreatorId
) : ICommand<Result>;

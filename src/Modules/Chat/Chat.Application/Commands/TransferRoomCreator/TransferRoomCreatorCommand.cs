using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.TransferRoomCreator;

public sealed record TransferRoomCreatorCommand(
    Guid RoomId,
    Guid NewCreatorId
) : ICommand<Result>;

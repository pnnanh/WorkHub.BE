using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.MarkAsRead;

public sealed record MarkAsReadCommand(
    Guid RoomId,
    Guid LastReadMessageId) : ICommand<Result>;

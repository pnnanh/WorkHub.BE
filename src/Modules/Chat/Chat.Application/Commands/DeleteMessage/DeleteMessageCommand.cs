using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.DeleteMessage;

public sealed record DeleteMessageCommand(Guid MessageId) : ICommand<Result>;

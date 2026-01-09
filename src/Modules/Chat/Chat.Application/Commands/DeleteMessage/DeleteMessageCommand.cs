using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.DeleteMessage;

public sealed record DeleteMessageCommand(Guid MessageId) : ICommand<Result>;

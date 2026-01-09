using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.EditMessage;

public sealed record EditMessageCommand(
    Guid MessageId,
    string NewContent) : ICommand<Result>;

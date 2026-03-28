using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.EditMessage;

public sealed record EditMessageCommand(
    Guid MessageId,
    string NewContent) : ICommand<Result>;

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.UnpinMessage;

public sealed record UnpinMessageCommand(Guid MessageId) : ICommand<Result>;

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.PinMessage;

public sealed record PinMessageCommand(Guid MessageId) : ICommand<Result>;

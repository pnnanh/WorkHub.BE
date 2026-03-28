using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Commands.ReactToMessage;

public sealed record ReactToMessageCommand(
    Guid MessageId,
    Reaction Reaction) : ICommand<Result>;

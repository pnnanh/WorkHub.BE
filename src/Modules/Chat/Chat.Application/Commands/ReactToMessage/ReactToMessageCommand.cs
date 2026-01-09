using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace Chat.Application.Commands.ReactToMessage;

public sealed record ReactToMessageCommand(
    Guid MessageId,
    Reaction Reaction) : ICommand<Result>;

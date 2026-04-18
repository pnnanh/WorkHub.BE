using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Infrastructure.Outbox.Admin.Commands.RetryDeadLetter;

public sealed record RetryDeadLetterCommand(long DeadLetterId)
    : ICommand<Result>, IBypassOrganizationScope;

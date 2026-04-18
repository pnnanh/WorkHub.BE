using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Infrastructure.Outbox.Admin.Commands.AcknowledgeDeadLetter;

public sealed record AcknowledgeDeadLetterCommand(long DeadLetterId)
    : ICommand<Result>, IBypassOrganizationScope;

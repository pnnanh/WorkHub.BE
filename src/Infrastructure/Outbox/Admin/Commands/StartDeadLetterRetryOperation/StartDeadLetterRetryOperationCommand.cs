using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Infrastructure.Outbox.Admin.Commands.StartDeadLetterRetryOperation;

public sealed record StartDeadLetterRetryOperationCommand(
    Guid? TenantId,
    int BatchSize = 200,
    int MaxConcurrency = 4)
    : ICommand<Result<Guid>>, IBypassOrganizationScope;

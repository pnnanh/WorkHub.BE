using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Infrastructure.Outbox.Admin.Queries.GetDeadLetterRetryOperation;

public sealed record GetDeadLetterRetryOperationQuery(Guid OperationId)
    : IQuery<Result<DeadLetterRetryOperationDto>>, IBypassOrganizationScope;

public sealed record DeadLetterRetryOperationDto(
    Guid OperationId,
    Guid? TenantId,
    int TotalItems,
    int ProcessedItems,
    int SucceededItems,
    int FailedItems,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    string? Error);

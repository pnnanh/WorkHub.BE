namespace Infrastructure.Outbox.Admin.Operations;

public sealed record DeadLetterRetryOperationSnapshot(
    Guid OperationId,
    Guid? TenantId,
    int TotalItems,
    int ProcessedItems,
    int SucceededItems,
    int FailedItems,
    DeadLetterRetryOperationStatus Status,
    DateTime CreatedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    string? Error);

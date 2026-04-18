namespace Infrastructure.Outbox.Admin.Operations;

public interface IDeadLetterRetryOperationTracker
{
    DeadLetterRetryOperationSnapshot Create(Guid operationId, Guid? tenantId, int totalItems);

    void MarkRunning(Guid operationId);

    void MarkItemSucceeded(Guid operationId);

    void MarkItemFailed(Guid operationId);

    void MarkCompleted(Guid operationId);

    void MarkFailed(Guid operationId, string error);

    DeadLetterRetryOperationSnapshot? Get(Guid operationId);
}

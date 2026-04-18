using System.Collections.Concurrent;

namespace Infrastructure.Outbox.Admin.Operations;

public sealed class InMemoryDeadLetterRetryOperationTracker : IDeadLetterRetryOperationTracker
{
    private sealed class OperationState
    {
        private int _processedItems;
        private int _succeededItems;
        private int _failedItems;

        public required Guid OperationId { get; init; }
        public required Guid? TenantId { get; init; }
        public required int TotalItems { get; init; }
        public required DateTime CreatedAtUtc { get; init; }

        public DeadLetterRetryOperationStatus Status { get; set; } = DeadLetterRetryOperationStatus.Pending;
        public DateTime? StartedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public string? Error { get; set; }

        public void MarkItemSucceeded()
        {
            Interlocked.Increment(ref _processedItems);
            Interlocked.Increment(ref _succeededItems);
        }

        public void MarkItemFailed()
        {
            Interlocked.Increment(ref _processedItems);
            Interlocked.Increment(ref _failedItems);
        }

        public DeadLetterRetryOperationSnapshot Snapshot() => new(
            OperationId,
            TenantId,
            TotalItems,
            Interlocked.CompareExchange(ref _processedItems, 0, 0),
            Interlocked.CompareExchange(ref _succeededItems, 0, 0),
            Interlocked.CompareExchange(ref _failedItems, 0, 0),
            Status,
            CreatedAtUtc,
            StartedAtUtc,
            CompletedAtUtc,
            Error);
    }

    private readonly ConcurrentDictionary<Guid, OperationState> _operations = new();

    public DeadLetterRetryOperationSnapshot Create(Guid operationId, Guid? tenantId, int totalItems)
    {
        var state = new OperationState
        {
            OperationId = operationId,
            TenantId = tenantId,
            TotalItems = totalItems,
            CreatedAtUtc = DateTime.UtcNow
        };

        _operations[operationId] = state;
        return state.Snapshot();
    }

    public void MarkRunning(Guid operationId)
    {
        if (!_operations.TryGetValue(operationId, out var state))
        {
            return;
        }

        state.Status = DeadLetterRetryOperationStatus.Running;
        state.StartedAtUtc ??= DateTime.UtcNow;
    }

    public void MarkItemSucceeded(Guid operationId)
    {
        if (_operations.TryGetValue(operationId, out var state))
        {
            state.MarkItemSucceeded();
        }
    }

    public void MarkItemFailed(Guid operationId)
    {
        if (_operations.TryGetValue(operationId, out var state))
        {
            state.MarkItemFailed();
        }
    }

    public void MarkCompleted(Guid operationId)
    {
        if (!_operations.TryGetValue(operationId, out var state))
        {
            return;
        }

        state.Status = DeadLetterRetryOperationStatus.Completed;
        state.CompletedAtUtc = DateTime.UtcNow;
    }

    public void MarkFailed(Guid operationId, string error)
    {
        if (!_operations.TryGetValue(operationId, out var state))
        {
            return;
        }

        state.Status = DeadLetterRetryOperationStatus.Failed;
        state.Error = error;
        state.CompletedAtUtc = DateTime.UtcNow;
    }

    public DeadLetterRetryOperationSnapshot? Get(Guid operationId)
    {
        return _operations.TryGetValue(operationId, out var state)
            ? state.Snapshot()
            : null;
    }
}

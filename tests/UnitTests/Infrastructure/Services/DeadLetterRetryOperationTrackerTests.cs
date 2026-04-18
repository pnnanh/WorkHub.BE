using Infrastructure.Outbox.Admin.Operations;

namespace UnitTests.Infrastructure.Services;

public sealed class DeadLetterRetryOperationTrackerTests
{
    [Fact(DisplayName = "S1-15 Tracker should create and return pending operation snapshot")]
    public void Create_ShouldReturnPendingSnapshot()
    {
        var tracker = new InMemoryDeadLetterRetryOperationTracker();
        var operationId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        var snapshot = tracker.Create(operationId, tenantId, totalItems: 5);

        Assert.Equal(operationId, snapshot.OperationId);
        Assert.Equal(tenantId, snapshot.TenantId);
        Assert.Equal(5, snapshot.TotalItems);
        Assert.Equal(DeadLetterRetryOperationStatus.Pending, snapshot.Status);
        Assert.Equal(0, snapshot.ProcessedItems);
        Assert.Equal(0, snapshot.SucceededItems);
        Assert.Equal(0, snapshot.FailedItems);
    }

    [Fact(DisplayName = "S1-15 Tracker should update success and failure progress counters")]
    public void ProgressUpdates_ShouldUpdateCounters()
    {
        var tracker = new InMemoryDeadLetterRetryOperationTracker();
        var operationId = Guid.NewGuid();
        tracker.Create(operationId, tenantId: null, totalItems: 3);

        tracker.MarkRunning(operationId);
        tracker.MarkItemSucceeded(operationId);
        tracker.MarkItemFailed(operationId);

        var snapshot = tracker.Get(operationId);

        Assert.NotNull(snapshot);
        Assert.Equal(DeadLetterRetryOperationStatus.Running, snapshot!.Status);
        Assert.Equal(2, snapshot.ProcessedItems);
        Assert.Equal(1, snapshot.SucceededItems);
        Assert.Equal(1, snapshot.FailedItems);
        Assert.NotNull(snapshot.StartedAtUtc);
    }

    [Fact(DisplayName = "S1-15 Tracker should mark completed operation")]
    public void MarkCompleted_ShouldSetCompletedState()
    {
        var tracker = new InMemoryDeadLetterRetryOperationTracker();
        var operationId = Guid.NewGuid();
        tracker.Create(operationId, tenantId: null, totalItems: 1);

        tracker.MarkRunning(operationId);
        tracker.MarkItemSucceeded(operationId);
        tracker.MarkCompleted(operationId);

        var snapshot = tracker.Get(operationId);

        Assert.NotNull(snapshot);
        Assert.Equal(DeadLetterRetryOperationStatus.Completed, snapshot!.Status);
        Assert.Equal(1, snapshot.ProcessedItems);
        Assert.Equal(1, snapshot.SucceededItems);
        Assert.NotNull(snapshot.CompletedAtUtc);
    }
}

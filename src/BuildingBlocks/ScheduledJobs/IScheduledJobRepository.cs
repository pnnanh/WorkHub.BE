namespace BuildingBlocks.ScheduledJobs;

/// <summary>
/// Repository interface for scheduled jobs
/// </summary>
public interface IScheduledJobRepository
{
    /// <summary>
    /// Add a new scheduled job
    /// </summary>
    Task AddAsync(ScheduledJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Add multiple scheduled jobs
    /// </summary>
    Task AddRangeAsync(IEnumerable<ScheduledJob> jobs, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get jobs that are due for processing
    /// </summary>
    Task<IReadOnlyList<ScheduledJob>> GetDueJobsAsync(
        int batchSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update a scheduled job
    /// </summary>
    Task UpdateAsync(ScheduledJob job, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a job by ID
    /// </summary>
    Task<ScheduledJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get jobs by entity reference
    /// </summary>
    Task<IReadOnlyList<ScheduledJob>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel all pending jobs for an entity
    /// </summary>
    Task CancelByEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Delete completed jobs older than the specified date
    /// </summary>
    Task<int> DeleteCompletedBeforeAsync(
        DateTime cutoffDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get job statistics
    /// </summary>
    Task<ScheduledJobStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Statistics about scheduled jobs
/// </summary>
public record ScheduledJobStatistics(
    int PendingCount,
    int ProcessingCount,
    int CompletedCount,
    int FailedCount,
    int CancelledCount);

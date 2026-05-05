namespace WorkHub.OutboxWorker.Services;

/// <summary>
/// Orchestrates all data-retention cleanup jobs with per-step error isolation.
/// A failure in one step does not prevent subsequent steps from running.
/// </summary>
public interface IRetentionCleanupOrchestrator
{
    /// <summary>
    /// Runs all retention cleanup tasks and returns a summary of results.
    /// Each task is executed independently; failures are logged but do not abort the run.
    /// </summary>
    Task<RetentionCleanupResult> RunAllAsync(CancellationToken cancellationToken);
}

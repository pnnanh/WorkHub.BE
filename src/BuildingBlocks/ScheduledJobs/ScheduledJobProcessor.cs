using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.ScheduledJobs;

/// <summary>
/// Processes scheduled jobs - similar to OutboxProcessor
/// </summary>
public sealed class ScheduledJobProcessor
{
    private readonly IScheduledJobRepository _repository;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScheduledJobProcessor> _logger;

    public ScheduledJobProcessor(
        IScheduledJobRepository repository,
        IServiceProvider serviceProvider,
        ILogger<ScheduledJobProcessor> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Process a batch of due scheduled jobs
    /// </summary>
    public async Task<int> ProcessAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var dueJobs = await _repository.GetDueJobsAsync(batchSize, cancellationToken);

        if (dueJobs.Count == 0)
        {
            return 0;
        }

        _logger.LogDebug("Processing {Count} due scheduled jobs", dueJobs.Count);

        var handlers = _serviceProvider.GetServices<IScheduledJobHandler>()
            .ToDictionary(h => h.JobType, h => h);

        var processedCount = 0;

        foreach (var job in dueJobs)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var success = await ProcessJobAsync(job, handlers, cancellationToken);
            if (success)
            {
                processedCount++;
            }
        }

        return processedCount;
    }

    private async Task<bool> ProcessJobAsync(
        ScheduledJob job,
        Dictionary<string, IScheduledJobHandler> handlers,
        CancellationToken cancellationToken)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["JobId"] = job.Id,
            ["JobType"] = job.JobType,
            ["EntityId"] = job.EntityId?.ToString() ?? "N/A"
        });

        try
        {
            // Mark as processing
            job.MarkAsProcessing();
            await _repository.UpdateAsync(job, cancellationToken);

            // Find handler
            if (!handlers.TryGetValue(job.JobType, out var handler))
            {
                _logger.LogWarning("No handler found for job type: {JobType}", job.JobType);
                job.MarkAsFailed($"No handler registered for job type: {job.JobType}");
                await _repository.UpdateAsync(job, cancellationToken);
                return false;
            }

            // Execute handler
            await handler.HandleAsync(job, cancellationToken);

            // Mark as completed
            job.MarkAsCompleted();
            await _repository.UpdateAsync(job, cancellationToken);

            _logger.LogDebug("Successfully processed job {JobId}", job.Id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing job {JobId}: {Error}", job.Id, ex.Message);

            job.MarkAsFailed(ex.Message);
            await _repository.UpdateAsync(job, cancellationToken);

            if (job.Status == ScheduledJobStatus.Failed)
            {
                _logger.LogWarning(
                    "Job {JobId} permanently failed after {RetryCount} attempts",
                    job.Id, job.RetryCount);
            }
            else
            {
                _logger.LogInformation(
                    "Job {JobId} scheduled for retry at {RetryTime}",
                    job.Id, job.ScheduledAt);
            }

            return false;
        }
    }

    /// <summary>
    /// Cleanup old completed jobs
    /// </summary>
    public async Task<int> CleanupAsync(int retentionDays, CancellationToken cancellationToken = default)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
        var deletedCount = await _repository.DeleteCompletedBeforeAsync(cutoffDate, cancellationToken);

        if (deletedCount > 0)
        {
            _logger.LogInformation(
                "Cleaned up {Count} completed scheduled jobs older than {Days} days",
                deletedCount, retentionDays);
        }

        return deletedCount;
    }
}

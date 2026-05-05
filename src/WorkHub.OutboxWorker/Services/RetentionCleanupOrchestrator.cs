using Microsoft.Extensions.Logging;

namespace WorkHub.OutboxWorker.Services;

/// <summary>
/// Runs all data-retention cleanup steps in sequence, isolating failures per step
/// so that a single failure does not prevent subsequent cleanup tasks from running.
/// </summary>
public sealed class RetentionCleanupOrchestrator : IRetentionCleanupOrchestrator
{
    private readonly ICleanupService _cleanupService;
    private readonly ILogger<RetentionCleanupOrchestrator> _logger;

    public RetentionCleanupOrchestrator(
        ICleanupService cleanupService,
        ILogger<RetentionCleanupOrchestrator> logger)
    {
        _cleanupService = cleanupService;
        _logger = logger;
    }

    public async Task<RetentionCleanupResult> RunAllAsync(CancellationToken cancellationToken)
    {
        var startedAt = DateTimeOffset.UtcNow;
        _logger.LogInformation("Retention cleanup started at {StartedAt}", startedAt);

        var steps = new List<RetentionCleanupStepResult>
        {
            await RunStepAsync("Notifications",       ct => _cleanupService.CleanupOldNotificationsAsync(ct),       cancellationToken),
            await RunStepAsync("SoftDeletedFiles",    ct => _cleanupService.CleanupSoftDeletedFilesAsync(ct),        cancellationToken),
            await RunStepAsync("ExpiredTokens",       ct => _cleanupService.CleanupExpiredTokensAsync(ct),           cancellationToken),
            await RunStepAsync("ProcessedOutbox",     ct => _cleanupService.CleanupProcessedOutboxMessagesAsync(ct), cancellationToken),
            await RunStepAsync("AuditLogs",           ct => _cleanupService.CleanupOldAuditLogsAsync(ct),            cancellationToken),
            await RunStepAsync("IdempotencyRecords",  ct => _cleanupService.CleanupOldIdempotencyRecordsAsync(ct),   cancellationToken),
        };

        var completedAt = DateTimeOffset.UtcNow;
        var result = new RetentionCleanupResult
        {
            StartedAt = startedAt,
            CompletedAt = completedAt,
            Steps = steps.AsReadOnly(),
        };

        if (result.HasErrors)
        {
            var failed = string.Join(", ", steps.Where(s => !s.Succeeded).Select(s => s.StepName));
            _logger.LogWarning(
                "Retention cleanup completed with errors in steps [{FailedSteps}]. Duration: {Duration}",
                failed, result.Duration);
        }
        else
        {
            _logger.LogInformation(
                "Retention cleanup completed successfully. Duration: {Duration}", result.Duration);
        }

        return result;
    }

    private async Task<RetentionCleanupStepResult> RunStepAsync(
        string stepName,
        Func<CancellationToken, Task> step,
        CancellationToken cancellationToken)
    {
        var stepStart = DateTimeOffset.UtcNow;
        try
        {
            await step(cancellationToken);
            var duration = DateTimeOffset.UtcNow - stepStart;
            _logger.LogDebug("Cleanup step '{StepName}' succeeded in {Duration}", stepName, duration);
            return new RetentionCleanupStepResult { StepName = stepName, Succeeded = true, Duration = duration };
        }
        catch (OperationCanceledException)
        {
            throw; // propagate cancellation so the background service can stop cleanly
        }
        catch (Exception ex)
        {
            var duration = DateTimeOffset.UtcNow - stepStart;
            _logger.LogError(ex, "Cleanup step '{StepName}' failed after {Duration}", stepName, duration);
            return new RetentionCleanupStepResult
            {
                StepName = stepName,
                Succeeded = false,
                ErrorMessage = ex.Message,
                Duration = duration,
            };
        }
    }
}

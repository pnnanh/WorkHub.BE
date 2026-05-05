using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WorkHub.OutboxWorker.Services;

namespace WorkHub.OutboxWorker.BackgroundServices;

/// <summary>
/// Background service that runs cleanup tasks daily at 2 AM UTC
/// - Deletes old read notifications (>30 days)
/// - Deletes soft-deleted files (>7 days)
/// - Purges expired refresh tokens
/// - Cleans processed outbox messages (>7 days)
/// </summary>
public sealed class CleanupBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CleanupBackgroundService> _logger;
    private int _consecutiveFailures;
    
    // Run cleanup at 2 AM UTC
    private static readonly TimeSpan ScheduledTime = new(2, 0, 0);

    public CleanupBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<CleanupBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cleanup Background Service started at {Time}", DateTime.UtcNow);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var nextRun = CalculateNextRunTime(now);
            var delay = nextRun - now;

            _logger.LogInformation("Next cleanup scheduled for {NextRun} UTC (in {Delay})", 
                nextRun, delay);

            try
            {
                // Wait until scheduled time
                await Task.Delay(delay, stoppingToken);
                
                // Run cleanup jobs
                await RunCleanupJobsAsync(stoppingToken);
                _consecutiveFailures = 0;
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Cleanup Background Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _consecutiveFailures++;
                _logger.LogError(ex, "Error in cleanup processing");

                await Task.Delay(CalculateErrorDelay(), stoppingToken);
            }
        }

        _logger.LogInformation("Cleanup Background Service stopped at {Time}", DateTime.UtcNow);
    }

    private static DateTime CalculateNextRunTime(DateTime now)
    {
        var todayScheduled = now.Date.Add(ScheduledTime);
        
        // If we've passed today's scheduled time, run tomorrow
        return now > todayScheduled 
            ? todayScheduled.AddDays(1) 
            : todayScheduled;
    }

    private async Task RunCleanupJobsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("=== Starting cleanup jobs at {Time} UTC ===", DateTime.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<IRetentionCleanupOrchestrator>();

        var result = await orchestrator.RunAllAsync(cancellationToken);

        _logger.LogInformation("=== Cleanup jobs finished at {Time} UTC (took {Duration}, errors: {HasErrors}) ===",
            DateTime.UtcNow, result.Duration, result.HasErrors);

        if (result.HasErrors)
        {
            // Treat partial failures as a non-fatal exception so the service retries tomorrow
            // rather than crashing the process.
            throw new InvalidOperationException(
                $"Retention cleanup completed with errors in: {string.Join(", ", result.Steps.Where(s => !s.Succeeded).Select(s => s.StepName))}");
        }
    }

    private TimeSpan CalculateErrorDelay()
    {
        var delayedSeconds = 60d * Math.Pow(2, _consecutiveFailures - 1);
        return TimeSpan.FromSeconds(Math.Min(delayedSeconds, 300));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Cleanup Background Service shutting down gracefully...");
        await base.StopAsync(cancellationToken);
    }
}

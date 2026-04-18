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
        var cleanupService = scope.ServiceProvider.GetRequiredService<ICleanupService>();

        var startTime = DateTime.UtcNow;

        try
        {
            // Run all cleanup jobs sequentially
            await cleanupService.CleanupOldNotificationsAsync(cancellationToken);
            await cleanupService.CleanupSoftDeletedFilesAsync(cancellationToken);
            await cleanupService.CleanupExpiredTokensAsync(cancellationToken);
            await cleanupService.CleanupProcessedOutboxMessagesAsync(cancellationToken);
            await cleanupService.CleanupOldAuditLogsAsync(cancellationToken);

            var duration = DateTime.UtcNow - startTime;
            _logger.LogInformation("=== Cleanup jobs completed at {Time} UTC (took {Duration}) ===", 
                DateTime.UtcNow, duration);
        }
        catch (Exception ex)
        {
            var duration = DateTime.UtcNow - startTime;
            _logger.LogError(ex, "Cleanup jobs failed after {Duration}", duration);
            throw;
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

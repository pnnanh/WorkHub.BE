using BuildingBlocks.ScheduledJobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WorkHub.OutboxWorker.BackgroundServices;

/// <summary>
/// Background service that processes scheduled jobs
/// Similar to OutboxBackgroundService but for scheduled/delayed jobs
/// </summary>
public sealed class ScheduledJobBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScheduledJobBackgroundService> _logger;
    private readonly ScheduledJobOptions _options;
    private int _consecutiveFailures;

    public ScheduledJobBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<ScheduledJobOptions> options,
        ILogger<ScheduledJobBackgroundService> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Scheduled job processor started. Processing interval: {Interval}s, Batch size: {BatchSize}",
            _options.ProcessingIntervalSeconds,
            _options.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessJobsAsync(stoppingToken);
                _consecutiveFailures = 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _consecutiveFailures++;
                _logger.LogError(ex, "Error in scheduled job processing cycle");
            }

            var delay = CalculateDelay();
            await Task.Delay(delay, stoppingToken);
        }

        _logger.LogInformation("Scheduled job processor stopped");
    }

    private async Task ProcessJobsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<ScheduledJobProcessor>();

        var processedCount = await processor.ProcessAsync(_options.BatchSize, cancellationToken);

        if (processedCount > 0)
        {
            _logger.LogDebug("Processed {Count} scheduled jobs in this cycle", processedCount);
        }
    }

    private TimeSpan CalculateDelay()
    {
        if (_consecutiveFailures <= 0)
        {
            return TimeSpan.FromSeconds(_options.ProcessingIntervalSeconds);
        }

        var delayedSeconds = _options.ProcessingIntervalSeconds * Math.Pow(2, _consecutiveFailures - 1);
        return TimeSpan.FromSeconds(Math.Min(delayedSeconds, 300));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Scheduled Job Background Service shutting down gracefully...");

        try
        {
            // Process any due jobs before shutdown
            await ProcessJobsAsync(cancellationToken);
            _logger.LogInformation("Final scheduled job batch processed successfully");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to process final scheduled jobs during shutdown");
        }

        await base.StopAsync(cancellationToken);
    }
}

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
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in scheduled job processing cycle");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(_options.ProcessingIntervalSeconds),
                stoppingToken);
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
}

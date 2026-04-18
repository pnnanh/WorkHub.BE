using BuildingBlocks.Outbox;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WorkHub.OutboxWorker.BackgroundServices;

/// <summary>
/// Background service that processes outbox messages at regular intervals
/// PLAN A: Worker Service component - runs independently from Web API
/// </summary>
public sealed class OutboxBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxBackgroundService> _logger;
    private readonly OutboxOptions _options;
    private DateTime _lastCleanupTime = DateTime.UtcNow;
    private int _consecutiveFailures;

    public OutboxBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<OutboxOptions> options,
        ILogger<OutboxBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox Background Service started at {Time}", DateTime.UtcNow);

        // Small delay on startup to allow infrastructure to initialize
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();

                // Process outbox messages
                await processor.ProcessAsync(stoppingToken);

                // Run cleanup once per hour (top of the hour)
                if (ShouldRunCleanup())
                {
                    _logger.LogInformation("Starting outbox cleanup...");
                    await processor.CleanupAsync(stoppingToken);
                    _lastCleanupTime = DateTime.UtcNow;
                }

                _consecutiveFailures = 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _consecutiveFailures++;
                _logger.LogError(ex, "Error in outbox processing cycle");
            }

            var delay = CalculateDelay();
            await Task.Delay(delay, stoppingToken);
        }

        _logger.LogInformation("Outbox Background Service stopped at {Time}", DateTime.UtcNow);
    }

    private bool ShouldRunCleanup()
    {
        // Run cleanup once per hour
        return (DateTime.UtcNow - _lastCleanupTime).TotalHours >= 1;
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
        _logger.LogInformation("Outbox Background Service shutting down gracefully...");

        try
        {
            // Process any remaining messages before shutdown
            using var scope = _scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();
            await processor.ProcessAsync(cancellationToken);
            _logger.LogInformation("Final outbox batch processed successfully");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to process final outbox batch during shutdown");
        }

        await base.StopAsync(cancellationToken);
    }
}

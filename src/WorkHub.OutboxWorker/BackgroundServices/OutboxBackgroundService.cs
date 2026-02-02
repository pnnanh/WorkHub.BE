using BuildingBlocks.Outbox;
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
    private readonly OutboxProcessor _processor;
    private readonly ILogger<OutboxBackgroundService> _logger;
    private readonly OutboxOptions _options;
    private DateTime _lastCleanupTime = DateTime.UtcNow;

    public OutboxBackgroundService(
        OutboxProcessor processor,
        IOptions<OutboxOptions> options,
        ILogger<OutboxBackgroundService> logger)
    {
        _processor = processor;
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
                // Process outbox messages
                await _processor.ProcessAsync(stoppingToken);
                
                // Run cleanup once per hour (top of the hour)
                if (ShouldRunCleanup())
                {
                    _logger.LogInformation("Starting outbox cleanup...");
                    await _processor.CleanupAsync(stoppingToken);
                    _lastCleanupTime = DateTime.UtcNow;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in outbox processing cycle");
            }

            // Wait before next processing cycle
            await Task.Delay(
                TimeSpan.FromSeconds(_options.ProcessingIntervalSeconds), 
                stoppingToken);
        }

        _logger.LogInformation("Outbox Background Service stopped at {Time}", DateTime.UtcNow);
    }

    private bool ShouldRunCleanup()
    {
        // Run cleanup once per hour
        return (DateTime.UtcNow - _lastCleanupTime).TotalHours >= 1;
    }
}

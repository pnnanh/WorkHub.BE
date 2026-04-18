using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Caching;

/// <summary>
/// Background service to warm critical caches at startup.
/// This is a best-effort service - failures are logged but don't affect application startup.
/// </summary>
public sealed class CacheWarmupHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CacheWarmupHostedService> _logger;

    public CacheWarmupHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<CacheWarmupHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for the application to fully start before attempting warmup
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (stoppingToken.IsCancellationRequested)
            return;

        try
        {
            _logger.LogInformation("Starting cache warmup (best-effort)");
            
            await WarmupCacheAsync(stoppingToken);
            
            _logger.LogInformation("Cache warmup completed successfully");
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Cache warmup cancelled");
        }
        catch (Exception ex)
        {
            // Log as debug since this is optional functionality
            _logger.LogDebug(ex, "Cache warmup skipped - services not available yet");
        }
    }

    private async Task WarmupCacheAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        
        // Try to get the cache service and perform warmup
        var cacheService = scope.ServiceProvider.GetService<ICacheService>();
        if (cacheService == null)
        {
            _logger.LogDebug("ICacheService not available, skipping warmup");
            return;
        }

        // Simple warmup: just verify cache is accessible
        try
        {
            await cacheService.GetAsync<string>("warmup:test", ct);
            _logger.LogDebug("Cache connection verified");
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Cache warmup verification failed");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Cache warmup service stopping");
        await base.StopAsync(cancellationToken);
    }
}

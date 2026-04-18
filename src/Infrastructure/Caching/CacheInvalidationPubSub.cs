using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Infrastructure.Caching;

/// <summary>
/// Publishes cache invalidation events via Redis Pub/Sub
/// </summary>
public interface ICacheInvalidationPublisher
{
    Task InvalidateAsync(string pattern, CancellationToken ct = default);
    Task InvalidateTagAsync(string tag, CancellationToken ct = default);
}

public sealed class RedisCacheInvalidationPublisher : ICacheInvalidationPublisher
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisCacheInvalidationPublisher> _logger;

    public RedisCacheInvalidationPublisher(
        IConnectionMultiplexer redis,
        ILogger<RedisCacheInvalidationPublisher> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task InvalidateAsync(string pattern, CancellationToken ct = default)
    {
        var subscriber = _redis.GetSubscriber();
        await subscriber.PublishAsync(RedisChannel.Literal("cache:invalidate"), pattern);

        _logger.LogInformation("Published cache invalidation for pattern {Pattern}", pattern);
    }

    public async Task InvalidateTagAsync(string tag, CancellationToken ct = default)
    {
        var subscriber = _redis.GetSubscriber();
        await subscriber.PublishAsync(RedisChannel.Literal("cache:invalidate:tag"), tag);

        _logger.LogInformation("Published cache invalidation for tag {Tag}", tag);
    }
}

/// <summary>
/// Background service that listens for cache invalidation events
/// </summary>
public sealed class CacheInvalidationSubscriber : BackgroundService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ICacheService _cacheService;
    private readonly ITaggedCacheService _taggedCacheService;
    private readonly ILogger<CacheInvalidationSubscriber> _logger;

    public CacheInvalidationSubscriber(
        IConnectionMultiplexer redis,
        ICacheService cacheService,
        ITaggedCacheService taggedCacheService,
        ILogger<CacheInvalidationSubscriber> logger)
    {
        _redis = redis;
        _cacheService = cacheService;
        _taggedCacheService = taggedCacheService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscriber = _redis.GetSubscriber();

        await subscriber.SubscribeAsync(RedisChannel.Literal("cache:invalidate"), async (channel, pattern) =>
        {
            try
            {
                await _cacheService.RemoveByPrefixAsync(pattern!, stoppingToken);
                _logger.LogInformation("Invalidated cache pattern {Pattern}", pattern);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating cache pattern {Pattern}", pattern);
            }
        });

        await subscriber.SubscribeAsync(RedisChannel.Literal("cache:invalidate:tag"), async (channel, tag) =>
        {
            try
            {
                await _taggedCacheService.InvalidateByTagAsync(tag!, stoppingToken);
                _logger.LogInformation("Invalidated cache tag {Tag}", tag);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error invalidating cache tag {Tag}", tag);
            }
        });

        _logger.LogInformation("Cache invalidation subscriber started");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Cache invalidation subscriber stopping");

        try
        {
            var subscriber = _redis.GetSubscriber();
            await subscriber.UnsubscribeAllAsync();
            _logger.LogInformation("Unsubscribed from all cache invalidation channels");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error unsubscribing from cache invalidation channels during shutdown");
        }

        await base.StopAsync(cancellationToken);
    }
}

using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Json;

namespace Infrastructure.Caching;

/// <summary>
/// Redis cache service implementation using IDistributedCache
/// </summary>
public sealed class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly IConnectionMultiplexer? _connectionMultiplexer;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> KeyLocks = new();

    public RedisCacheService(
        IDistributedCache cache,
        ILogger<RedisCacheService> logger,
        IConnectionMultiplexer? connectionMultiplexer = null)
    {
        _cache = cache;
        _logger = logger;
        _connectionMultiplexer = connectionMultiplexer;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var data = await _cache.GetStringAsync(key, cancellationToken);

        return data is null ? default : JsonSerializer.Deserialize<T>(data, _jsonOptions);
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(value, _jsonOptions);

        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromHours(1)
        };

        await _cache.SetStringAsync(key, json, options, cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        await _cache.RemoveAsync(key, cancellationToken);
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        var value = await _cache.GetStringAsync(key, cancellationToken);
        return value is not null;
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        if (_connectionMultiplexer?.IsConnected != true)
        {
            throw new InvalidOperationException(
                "Redis connection is not available. Ensure IConnectionMultiplexer is registered in DI.");
        }

        try
        {
            var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());

            // SCAN with pattern to find matching keys (non-blocking, works for large keyspaces)
            var keys = server.Keys(pattern: $"{prefix}*", pageSize: 1000).ToArray();

            if (keys.Length > 0)
            {
                var db = _connectionMultiplexer.GetDatabase();

                // Delete in batches using KeyDeleteAsync(RedisKey[]) — single round-trip per batch
                const int batchSize = 100;
                for (int i = 0; i < keys.Length; i += batchSize)
                {
                    var batch = keys.AsSpan(i, Math.Min(batchSize, keys.Length - i)).ToArray();
                    await db.KeyDeleteAsync(batch);
                }
            }
        }
        catch (Exception ex)
        {
            // Log and continue — stale keys will expire naturally
            _logger.LogWarning(ex, "Failed to remove cache keys with prefix '{Prefix}'. Keys will expire naturally.", prefix);
        }
    }

    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        // Fast path: check cache without lock
        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached is not null)
            return cached;

        // Slow path: acquire per-key lock to prevent stampede
        var keyLock = KeyLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await keyLock.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring lock
            cached = await GetAsync<T>(key, cancellationToken);
            if (cached is not null)
                return cached;

            var value = await factory(cancellationToken);
            if (value is not null)
            {
                await SetAsync(key, value, expiration, cancellationToken);
            }

            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }
}

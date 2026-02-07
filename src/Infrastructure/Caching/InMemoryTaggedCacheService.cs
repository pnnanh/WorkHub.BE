using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Infrastructure.Caching;

/// <summary>
/// In-memory tagged cache service implementation (fallback when Redis is not available)
/// </summary>
public sealed class InMemoryTaggedCacheService : ITaggedCacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<InMemoryTaggedCacheService> _logger;
    private readonly ConcurrentDictionary<string, HashSet<string>> _tagIndex = new();

    public InMemoryTaggedCacheService(
        IDistributedCache cache,
        ILogger<InMemoryTaggedCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var data = await _cache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrEmpty(data))
                return default;

            return JsonSerializer.Deserialize<T>(data);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting tagged cache value for key {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var data = JsonSerializer.Serialize(value);
            var options = new DistributedCacheEntryOptions();

            if (expiration.HasValue)
                options.AbsoluteExpirationRelativeToNow = expiration.Value;

            await _cache.SetStringAsync(key, data, options, cancellationToken);

            // Store tag associations
            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    _tagIndex.AddOrUpdate(
                        tag,
                        _ => new HashSet<string> { key },
                        (_, set) =>
                        {
                            set.Add(key);
                            return set;
                        });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error setting tagged cache value for key {Key}", key);
        }
    }

    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken cancellationToken = default)
    {
        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached != null)
            return cached;

        var value = await factory(cancellationToken);
        if (value != null)
        {
            await SetAsync(key, value, expiration, tags, cancellationToken);
        }

        return value;
    }

    public async Task InvalidateByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_tagIndex.TryRemove(tag, out var keys))
            {
                foreach (var key in keys)
                {
                    await _cache.RemoveAsync(key, cancellationToken);
                }

                _logger.LogInformation("Invalidated {Count} cache entries for tag {Tag}", keys.Count, tag);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error invalidating cache by tag {Tag}", tag);
        }
    }

    public async Task InvalidateByTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        foreach (var tag in tags)
        {
            await InvalidateByTagAsync(tag, cancellationToken);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);

            // Remove from tag index
            foreach (var kvp in _tagIndex)
            {
                kvp.Value.Remove(key);
                if (kvp.Value.Count == 0)
                {
                    _tagIndex.TryRemove(kvp.Key, out _);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error removing tagged cache value for key {Key}", key);
        }
    }
}


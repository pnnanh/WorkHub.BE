using Microsoft.Extensions.Logging;
using BuildingBlocks.Results;
using StackExchange.Redis;

namespace Infrastructure.Caching;

/// <summary>
/// Redis implementation of tag-based cache service
/// Uses Redis Sets to track cache keys by tag for efficient bulk invalidation
/// </summary>
public sealed class RedisTaggedCacheService : ITaggedCacheService
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> KeyLocks = new();

    private readonly IConnectionMultiplexer _redis;
    private readonly ICacheService _cacheService;
    private readonly ILogger<RedisTaggedCacheService> _logger;
    private const string TagPrefix = "cache:tag:";
    private const string KeyTagsPrefix = "cache:keytags:";

    public RedisTaggedCacheService(
        IConnectionMultiplexer redis,
        ICacheService cacheService,
        ILogger<RedisTaggedCacheService> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        return _cacheService.GetAsync<T>(key, cancellationToken);
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken cancellationToken = default)
    {
        // Set the main cache value
        await _cacheService.SetAsync(key, value, expiration, cancellationToken);

        // Associate with tags
        if (tags?.Length > 0)
        {
            await AssociateTagsAsync(key, tags, expiration);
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
        {
            return cached;
        }

        var keyLock = KeyLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await keyLock.WaitAsync(cancellationToken);
        try
        {
            cached = await GetAsync<T>(key, cancellationToken);
            if (cached != null)
            {
                return cached;
            }

            var value = await factory(cancellationToken);
            if (value != null)
            {
                await SetAsync(key, value, expiration, tags, cancellationToken);
            }

            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }

    public async Task InvalidateByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var tagKey = $"{TagPrefix}{tag}";

            // Get all keys associated with this tag
            var keys = await db.SetMembersAsync(tagKey);

            if (keys.Length == 0)
            {
                _logger.LogDebug("No cache keys found for tag {Tag}", tag);
                return;
            }

            _logger.LogInformation(
                "Invalidating {KeyCount} cache keys for tag {Tag}",
                keys.Length, tag);

            // Delete all cached values
            var tasks = new List<Task>();
            foreach (var key in keys)
            {
                var keyStr = key.ToString();
                tasks.Add(_cacheService.RemoveAsync(keyStr, cancellationToken));
                tasks.Add(RemoveKeyFromAllTagsAsync(db, keyStr));
            }

            await Task.WhenAll(tasks);

            // Delete the tag set itself
            await db.KeyDeleteAsync(tagKey);

            _logger.LogDebug("Successfully invalidated tag {Tag}", tag);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating cache by tag {Tag}", tag);
            throw new InvalidOperationException(ErrorCodes.CacheTagInvalidationFailed, ex);
        }
    }

    public async Task InvalidateByTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        var tasks = tags.Select(tag => InvalidateByTagAsync(tag, cancellationToken));
        await Task.WhenAll(tasks);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();

        // Remove from main cache
        await _cacheService.RemoveAsync(key, cancellationToken);

        // Remove from all associated tags
        await RemoveKeyFromAllTagsAsync(db, key);
    }

    private async Task AssociateTagsAsync(
        string key,
        string[] tags,
        TimeSpan? expiration)
    {
        var db = _redis.GetDatabase();
        var keyTagsKey = $"{KeyTagsPrefix}{key}";
        var effectiveExpiration = expiration ?? TimeSpan.FromHours(24);

        var tasks = new List<Task>();

        foreach (var tag in tags)
        {
            var tagKey = $"{TagPrefix}{tag}";

            // Add key to tag's set
            tasks.Add(db.SetAddAsync(tagKey, key));
            tasks.Add(db.KeyExpireAsync(tagKey, effectiveExpiration));

            // Track which tags are associated with this key
            tasks.Add(db.SetAddAsync(keyTagsKey, tag));
        }

        // Set expiration on the key-tags tracking set
        tasks.Add(db.KeyExpireAsync(keyTagsKey, effectiveExpiration));

        await Task.WhenAll(tasks);

        _logger.LogDebug(
            "Associated key {Key} with {TagCount} tags: {Tags}",
            key, tags.Length, string.Join(", ", tags));
    }

    private async Task RemoveKeyFromAllTagsAsync(IDatabase db, string key)
    {
        var keyTagsKey = $"{KeyTagsPrefix}{key}";

        // Get all tags associated with this key
        var tags = await db.SetMembersAsync(keyTagsKey);

        if (tags.Length > 0)
        {
            var tasks = new List<Task>();

            foreach (var tag in tags)
            {
                var tagKey = $"{TagPrefix}{tag}";
                tasks.Add(db.SetRemoveAsync(tagKey, key));
            }

            await Task.WhenAll(tasks);
        }

        // Remove the key-tags tracking set
        await db.KeyDeleteAsync(keyTagsKey);
    }
}

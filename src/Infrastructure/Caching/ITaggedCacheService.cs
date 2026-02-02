namespace Infrastructure.Caching;

/// <summary>
/// Interface for tag-based cache operations
/// Allows associating cache entries with tags for bulk invalidation
/// </summary>
public interface ITaggedCacheService
{
    /// <summary>
    /// Get a cached value by key
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Set a cached value with optional tags for grouped invalidation
    /// </summary>
    /// <param name="key">Cache key</param>
    /// <param name="value">Value to cache</param>
    /// <param name="expiration">Optional expiration time</param>
    /// <param name="tags">Tags to associate with this cache entry</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get or create a cached value with optional tags
    /// </summary>
    Task<T?> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalidate all cache entries associated with a specific tag
    /// </summary>
    Task InvalidateByTagAsync(string tag, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalidate all cache entries associated with multiple tags
    /// </summary>
    Task InvalidateByTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default);

    /// <summary>
    /// Remove a specific cache entry and its tag associations
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

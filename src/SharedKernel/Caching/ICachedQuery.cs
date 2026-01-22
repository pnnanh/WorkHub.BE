namespace SharedKernel.Caching;

/// <summary>
/// Marker interface for cacheable queries.
/// Implement this interface on query records to enable automatic caching.
/// </summary>
public interface ICachedQuery
{
    /// <summary>
    /// Unique cache key for this query.
    /// Should be deterministic based on query parameters.
    /// </summary>
    string CacheKey { get; }

    /// <summary>
    /// Time to live for the cached result.
    /// After this duration, the cache entry will expire.
    /// </summary>
    TimeSpan TimeToLive { get; }
}

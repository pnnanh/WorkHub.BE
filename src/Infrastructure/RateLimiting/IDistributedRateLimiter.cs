namespace Infrastructure.RateLimiting;

/// <summary>
/// Interface for distributed rate limiting
/// </summary>
public interface IDistributedRateLimiter
{
    /// <summary>
    /// Check if a request is allowed based on rate limiting rules
    /// </summary>
    /// <param name="key">Unique identifier for the rate limit (e.g., user ID, IP address)</param>
    /// <param name="maxRequests">Maximum number of requests allowed in the window</param>
    /// <param name="window">Time window for rate limiting</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Rate limit result indicating if request is allowed</returns>
    Task<RateLimitResult> CheckRateLimitAsync(
        string key, 
        int maxRequests, 
        TimeSpan window,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check rate limit with a specific limit name for different endpoints
    /// </summary>
    Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        string limitName,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reset the rate limit for a specific key
    /// </summary>
    Task ResetAsync(string key, CancellationToken cancellationToken = default);
}

namespace Infrastructure.RateLimiting;

/// <summary>
/// Result of a rate limit check
/// </summary>
/// <param name="IsAllowed">Whether the request is allowed</param>
/// <param name="CurrentCount">Current number of requests in the window</param>
/// <param name="Limit">Maximum allowed requests</param>
/// <param name="RetryAfterSeconds">Seconds until the rate limit resets (if blocked)</param>
public record RateLimitResult(
    bool IsAllowed, 
    int CurrentCount, 
    int Limit,
    int? RetryAfterSeconds = null);

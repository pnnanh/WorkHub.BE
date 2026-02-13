namespace Infrastructure.RateLimiting;

/// <summary>
/// No-operation rate limiter that always allows requests.
/// Used as a fallback when Redis is not available.
/// </summary>
internal sealed class NoOpRateLimiter : IDistributedRateLimiter
{
    public Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new RateLimitResult(
            IsAllowed: true,
            CurrentCount: 0,
            Limit: maxRequests,
            RetryAfterSeconds: null
        ));
    }

    public Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        string limitName,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new RateLimitResult(
            IsAllowed: true,
            CurrentCount: 0,
            Limit: maxRequests,
            RetryAfterSeconds: null
        ));
    }

    public Task ResetAsync(string key, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

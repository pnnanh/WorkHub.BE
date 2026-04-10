namespace Infrastructure.RateLimiting;

/// <summary>
/// In-memory fallback rate limiter used when Redis is unavailable.
/// Keeps abuse protection active instead of failing open.
/// </summary>
internal sealed class NoOpRateLimiter : IDistributedRateLimiter
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CounterState> Counters = new();

    public Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        return CheckRateLimitAsync(key, "default", maxRequests, window, cancellationToken);
    }

    public Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        string limitName,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var counterKey = $"{limitName}:{key}";

        var state = Counters.GetOrAdd(counterKey, _ => new CounterState
        {
            Count = 0,
            WindowStart = now
        });

        lock (state.Sync)
        {
            if (now - state.WindowStart >= window)
            {
                state.Count = 0;
                state.WindowStart = now;
            }

            if (state.Count >= maxRequests)
            {
                var retryAfter = Math.Max(1, (int)Math.Ceiling((state.WindowStart + window - now).TotalSeconds));
                return Task.FromResult(new RateLimitResult(
                    IsAllowed: false,
                    CurrentCount: state.Count,
                    Limit: maxRequests,
                    RetryAfterSeconds: retryAfter
                ));
            }

            state.Count++;
            return Task.FromResult(new RateLimitResult(
                IsAllowed: true,
                CurrentCount: state.Count,
                Limit: maxRequests,
                RetryAfterSeconds: null
            ));
        }
    }

    public Task ResetAsync(string key, CancellationToken cancellationToken = default)
    {
        foreach (var existingKey in Counters.Keys.Where(k => k.EndsWith($":{key}", StringComparison.Ordinal)))
        {
            Counters.TryRemove(existingKey, out _);
        }

        return Task.CompletedTask;
    }

    private sealed class CounterState
    {
        public int Count { get; set; }
        public DateTimeOffset WindowStart { get; set; }
        public object Sync { get; } = new();
    }
}

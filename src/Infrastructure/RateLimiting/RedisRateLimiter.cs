using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Infrastructure.RateLimiting;

/// <summary>
/// Redis-based distributed rate limiter using sliding window algorithm.
/// Uses Redis sorted sets for accurate rate limiting across multiple instances.
/// </summary>
public sealed class RedisRateLimiter : IDistributedRateLimiter
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisRateLimiter> _logger;

    // Lua script for atomic rate limiting operation
    // Uses sliding window with sorted sets for accurate limiting
    private const string RateLimitScript = @"
        local key = KEYS[1]
        local now = tonumber(ARGV[1])
        local window_start = tonumber(ARGV[2])
        local max_requests = tonumber(ARGV[3])
        local window_seconds = tonumber(ARGV[4])

        -- Remove expired entries outside the window
        redis.call('ZREMRANGEBYSCORE', key, '-inf', window_start)

        -- Count current requests in window
        local current_count = redis.call('ZCARD', key)

        if current_count < max_requests then
            -- Add new request with current timestamp as both score and member
            -- Use unique member to avoid collisions
            local member = now .. ':' .. math.random(1000000)
            redis.call('ZADD', key, now, member)
            redis.call('EXPIRE', key, window_seconds)
            return {1, current_count + 1, max_requests, 0}
        else
            -- Get the oldest entry to calculate retry-after
            local oldest = redis.call('ZRANGE', key, 0, 0, 'WITHSCORES')
            local retry_after = 0
            if oldest and #oldest > 0 then
                retry_after = math.ceil(oldest[2] + window_seconds - now)
                if retry_after < 0 then retry_after = 0 end
            end
            return {0, current_count, max_requests, retry_after}
        end
    ";

    public RedisRateLimiter(
        IConnectionMultiplexer redis,
        ILogger<RedisRateLimiter> logger)
    {
        _redis = redis ?? throw new ArgumentNullException(nameof(redis));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        return CheckRateLimitAsync(key, "default", maxRequests, window, cancellationToken);
    }

    public async Task<RateLimitResult> CheckRateLimitAsync(
        string key,
        string limitName,
        int maxRequests,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or empty", nameof(key));

        var redisKey = $"ratelimit:{limitName}:{key}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var windowStart = now - (long)window.TotalSeconds;

        try
        {
            var db = _redis.GetDatabase();

            var result = await db.ScriptEvaluateAsync(
                RateLimitScript,
                new RedisKey[] { redisKey },
                new RedisValue[] 
                { 
                    now, 
                    windowStart, 
                    maxRequests, 
                    (int)window.TotalSeconds 
                });

            var values = (RedisResult[]?)result;

            if (values == null || values.Length < 4)
            {
                _logger.LogWarning("Unexpected rate limit script result for key {Key}", redisKey);
                return new RateLimitResult(true, 0, maxRequests);
            }

            var isAllowed = (int)values[0] == 1;
            var currentCount = (int)values[1];
            var limit = (int)values[2];
            var retryAfter = (int)values[3];

            if (!isAllowed)
            {
                _logger.LogDebug(
                    "Rate limit exceeded for key {Key}: {Current}/{Limit}, retry after {RetryAfter}s",
                    redisKey, currentCount, limit, retryAfter);
            }

            return new RateLimitResult(
                IsAllowed: isAllowed,
                CurrentCount: currentCount,
                Limit: limit,
                RetryAfterSeconds: isAllowed ? null : retryAfter);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Redis connection failed for rate limiting, allowing request by default");
            // Fail open - allow request if Redis is unavailable
            return new RateLimitResult(true, 0, maxRequests);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking rate limit for key {Key}", redisKey);
            // Fail open - allow request if there's an error
            return new RateLimitResult(true, 0, maxRequests);
        }
    }

    public async Task ResetAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            
            // Delete all rate limit keys for this identifier
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            var pattern = $"ratelimit:*:{key}";
            
            await foreach (var redisKey in server.KeysAsync(pattern: pattern))
            {
                await db.KeyDeleteAsync(redisKey);
            }

            _logger.LogDebug("Reset rate limits for key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting rate limit for key {Key}", key);
        }
    }
}

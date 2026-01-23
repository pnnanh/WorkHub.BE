using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Net;

namespace WebApi.Middlewares;

/// <summary>
/// Rate limiting middleware to prevent abuse
/// Uses distributed cache (Redis) for rate limiting across multiple instances
/// </summary>
public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly RateLimitOptions _options;

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger,
        RateLimitOptions options)
    {
        _next = next;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context, IDistributedCache cache)
    {
        // Skip rate limiting for health checks and static files
        if (ShouldSkipRateLimiting(context))
        {
            await _next(context);
            return;
        }

        var clientId = GetClientIdentifier(context);
        var endpoint = context.Request.Path.Value ?? "/";
        
        var limit = GetRateLimit(endpoint);
        var cacheKey = $"ratelimit:{clientId}:{endpoint}";

        var requestCountStr = await cache.GetStringAsync(cacheKey);
        var requestCount = string.IsNullOrEmpty(requestCountStr) ? 0 : int.Parse(requestCountStr);

        if (requestCount >= limit.MaxRequests)
        {
            _logger.LogWarning("Rate limit exceeded for {ClientId} on {Endpoint}. Requests: {Count}/{Limit}",
                clientId, endpoint, requestCount, limit.MaxRequests);

            context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
            context.Response.Headers.Append("Retry-After", limit.WindowSeconds.ToString());
            
            await context.Response.WriteAsJsonAsync(new
            {
                error = "RateLimitExceeded",
                message = $"Too many requests. Please try again in {limit.WindowSeconds} seconds.",
                retryAfter = limit.WindowSeconds
            });
            return;
        }

        // Increment request count
        requestCount++;
        await cache.SetStringAsync(cacheKey, requestCount.ToString(), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(limit.WindowSeconds)
        });

        // Add rate limit headers
        context.Response.Headers.Append("X-RateLimit-Limit", limit.MaxRequests.ToString());
        context.Response.Headers.Append("X-RateLimit-Remaining", (limit.MaxRequests - requestCount).ToString());
        context.Response.Headers.Append("X-RateLimit-Reset", DateTimeOffset.UtcNow.AddSeconds(limit.WindowSeconds).ToUnixTimeSeconds().ToString());

        await _next(context);
    }

    private static bool ShouldSkipRateLimiting(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        return path.StartsWith("/health") ||
               path.StartsWith("/swagger") ||
               path.StartsWith("/_framework");
    }

    private static string GetClientIdentifier(HttpContext context)
    {
        // Try to get user ID from claims (authenticated users)
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
            return $"user:{userId}";

        // Fall back to IP address for anonymous users
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"ip:{ipAddress}";
    }

    private RateLimit GetRateLimit(string endpoint)
    {
        // Authentication endpoints - stricter limits
        if (endpoint.Contains("/auth/login") || endpoint.Contains("/auth/register"))
            return new RateLimit { MaxRequests = 5, WindowSeconds = 60 }; // 5 per minute

        // Password reset - very strict
        if (endpoint.Contains("/auth/forgot-password"))
            return new RateLimit { MaxRequests = 3, WindowSeconds = 300 }; // 3 per 5 minutes

        // File upload - moderate limits
        if (endpoint.Contains("/files/upload"))
            return new RateLimit { MaxRequests = 10, WindowSeconds = 60 }; // 10 per minute

        // Default - generous for normal API usage
        return _options.DefaultLimit;
    }
}

/// <summary>
/// Rate limit configuration
/// </summary>
public sealed class RateLimitOptions
{
    public RateLimit DefaultLimit { get; set; } = new() { MaxRequests = 100, WindowSeconds = 60 };
}

public sealed class RateLimit
{
    public int MaxRequests { get; set; }
    public int WindowSeconds { get; set; }
}

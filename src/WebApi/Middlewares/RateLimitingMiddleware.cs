using BuildingBlocks.Api;
using BuildingBlocks.Results;
using Infrastructure.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using DomainError = BuildingBlocks.Results.Error;
using DomainErrorCodes = BuildingBlocks.Results.ErrorCodes;

namespace WebApi.Middlewares;

/// <summary>
/// Rate limiting middleware to prevent abuse
/// Uses Redis-backed distributed rate limiting for consistency across multiple instances
/// </summary>
public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly DistributedRateLimitOptions _options;

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger,
        IOptions<DistributedRateLimitOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context, IDistributedRateLimiter? rateLimiter, IDistributedCache cache)
    {
        // Skip rate limiting for health checks and static files
        if (ShouldSkipRateLimiting(context))
        {
            await _next(context);
            return;
        }

        var clientId = GetClientIdentifier(context);
        
        // Check if client is whitelisted
        if (IsWhitelisted(clientId))
        {
            await _next(context);
            return;
        }

        var endpoint = context.Request.Path.Value ?? "/";
        var (limitName, maxRequests, windowSeconds) = GetRateLimit(endpoint);

        RateLimitResult result;

        // Use distributed rate limiter if available, otherwise fall back to simple cache-based limiting
        if (rateLimiter != null && _options.EnableDistributed)
        {
            result = await rateLimiter.CheckRateLimitAsync(
                clientId,
                limitName,
                maxRequests,
                TimeSpan.FromSeconds(windowSeconds));
        }
        else
        {
            result = await FallbackRateLimitAsync(cache, clientId, limitName, maxRequests, windowSeconds);
        }

        // Add rate limit headers
        context.Response.Headers.Append("X-RateLimit-Limit", result.Limit.ToString());
        context.Response.Headers.Append("X-RateLimit-Remaining", Math.Max(0, result.Limit - result.CurrentCount).ToString());
        context.Response.Headers.Append("X-RateLimit-Reset", DateTimeOffset.UtcNow.AddSeconds(windowSeconds).ToUnixTimeSeconds().ToString());

        if (!result.IsAllowed)
        {
            _logger.LogWarning(
                "Rate limit exceeded for {ClientId} on {Endpoint}. Requests: {Count}/{Limit}",
                clientId, endpoint, result.CurrentCount, result.Limit);

            context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
            
            var retryAfter = result.RetryAfterSeconds ?? windowSeconds;
            context.Response.Headers.Append("Retry-After", retryAfter.ToString());

            var error = DomainError.Validation(
                DomainErrorCodes.GeneralRateLimitExceeded,
                $"Too many requests. Please try again in {retryAfter} seconds.",
                new Dictionary<string, object>
                {
                    ["retryAfterSeconds"] = retryAfter
                });

            await WriteProblemAsync(context, error);
            return;
        }

        await _next(context);
    }

    /// <summary>
    /// Fallback rate limiting using IDistributedCache when Redis rate limiter is not available
    /// </summary>
    private static async Task<RateLimitResult> FallbackRateLimitAsync(
        IDistributedCache cache,
        string clientId,
        string limitName,
        int maxRequests,
        int windowSeconds)
    {
        var cacheKey = $"ratelimit:{limitName}:{clientId}";
        var requestCountStr = await cache.GetStringAsync(cacheKey);
        var requestCount = string.IsNullOrEmpty(requestCountStr) ? 0 : int.Parse(requestCountStr);

        if (requestCount >= maxRequests)
        {
            return new RateLimitResult(
                IsAllowed: false,
                CurrentCount: requestCount,
                Limit: maxRequests,
                RetryAfterSeconds: windowSeconds);
        }

        requestCount++;
        await cache.SetStringAsync(cacheKey, requestCount.ToString(), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(windowSeconds)
        });

        return new RateLimitResult(
            IsAllowed: true,
            CurrentCount: requestCount,
            Limit: maxRequests);
    }

    private static bool ShouldSkipRateLimiting(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        return path.StartsWith("/health") ||
               path.StartsWith("/swagger") ||
               path.StartsWith("/_framework") ||
               path.StartsWith("/hubs"); // Skip SignalR hubs
    }

    private bool IsWhitelisted(string clientId)
    {
        if (clientId.StartsWith("user:"))
        {
            var userId = clientId.Substring(5);
            return _options.WhitelistedUserIds.Contains(userId);
        }
        
        if (clientId.StartsWith("ip:"))
        {
            var ip = clientId.Substring(3);
            return _options.WhitelistedIps.Contains(ip);
        }

        return false;
    }

    private string GetClientIdentifier(HttpContext context)
    {
        var parts = new List<string>();

        // Get user ID from claims (authenticated users)
        if (_options.EnablePerUserLimiting)
        {
            var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                parts.Add($"user:{userId}");
            }
        }

        // Get IP address
        if (_options.EnablePerIpLimiting || parts.Count == 0)
        {
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            
            // Handle forwarded headers (for load balancers/proxies)
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                ipAddress = forwardedFor.Split(',').First().Trim();
            }

            parts.Add($"ip:{ipAddress}");
        }

        return string.Join(":", parts);
    }

    private (string LimitName, int MaxRequests, int WindowSeconds) GetRateLimit(string endpoint)
    {
        // Authentication endpoints - stricter limits
        if (endpoint.Contains("/auth/login") || endpoint.Contains("/auth/register"))
            return ("auth", _options.AuthRequestsPerMinute, 60);

        // Password reset - very strict
        if (endpoint.Contains("/auth/forgot-password") || endpoint.Contains("/auth/reset-password"))
            return ("password-reset", _options.PasswordResetRequestsPerMinute, 300);

        // File upload - moderate limits
        if (endpoint.Contains("/files/upload"))
            return ("file-upload", _options.FileUploadRequestsPerMinute, 60);

        // Search endpoints
        if (endpoint.Contains("/search"))
            return ("search", _options.SearchRequestsPerMinute, 60);

        // Chat/messaging endpoints
        if (endpoint.Contains("/chat") || endpoint.Contains("/messages"))
            return ("chat", _options.ChatRequestsPerMinute, 60);

        // Default - generous for normal API usage
        return ("default", _options.DefaultRequestsPerMinute, 60);
    }

    private static async Task WriteProblemAsync(HttpContext context, DomainError error)
    {
        var result = ResultExtensions.ToProblemDetails(error);
        context.Response.StatusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;

        if (result.Value is ProblemDetails problemDetails)
        {
            problemDetails.Instance = context.Request.Path;
            problemDetails.Extensions["traceId"] = context.TraceIdentifier;
            problemDetails.Extensions["timestamp"] = DateTime.UtcNow;
            await context.Response.WriteAsJsonAsync(problemDetails, context.RequestAborted);
            return;
        }

        await context.Response.WriteAsJsonAsync(result.Value, context.RequestAborted);
    }
}

/// <summary>
/// Legacy rate limit options for backwards compatibility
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

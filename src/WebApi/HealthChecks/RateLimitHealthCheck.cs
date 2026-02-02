using Infrastructure.RateLimiting;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace WebApi.HealthChecks;

/// <summary>
/// Health check for distributed rate limiting service
/// Verifies Redis connectivity and rate limiting operations
/// </summary>
public sealed class RateLimitHealthCheck : IHealthCheck
{
    private readonly IDistributedRateLimiter? _rateLimiter;
    private const string TestKey = "health-check:ratelimit";

    public RateLimitHealthCheck(IDistributedRateLimiter? rateLimiter = null)
    {
        _rateLimiter = rateLimiter;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (_rateLimiter == null)
        {
            return HealthCheckResult.Degraded(
                "Distributed rate limiter not configured - using fallback cache-based limiting",
                data: new Dictionary<string, object>
                {
                    ["Mode"] = "Fallback",
                    ["Distributed"] = false
                });
        }

        try
        {
            // Test rate limiting operation
            var result = await _rateLimiter.CheckRateLimitAsync(
                TestKey,
                "health-check",
                1000, // High limit for health check
                TimeSpan.FromSeconds(60),
                cancellationToken);

            // Reset the health check key
            await _rateLimiter.ResetAsync(TestKey, cancellationToken);

            return HealthCheckResult.Healthy(
                "Distributed rate limiter is operational",
                data: new Dictionary<string, object>
                {
                    ["Mode"] = "Distributed",
                    ["IsAllowed"] = result.IsAllowed,
                    ["CurrentCount"] = result.CurrentCount,
                    ["Limit"] = result.Limit
                });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Distributed rate limiter failed",
                ex,
                data: new Dictionary<string, object>
                {
                    ["Error"] = ex.Message
                });
        }
    }
}

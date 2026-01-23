using Infrastructure.Caching;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace WebApi.HealthChecks;

/// <summary>
/// Health check for caching service
/// Verifies Redis connectivity and basic operations
/// </summary>
public sealed class CacheHealthCheck : IHealthCheck
{
    private readonly ICacheService _cacheService;
    private const string TestKey = "health-check:cache";

    public CacheHealthCheck(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var testValue = DateTime.UtcNow.ToString("O");
            
            // Test write
            await _cacheService.SetAsync(TestKey, testValue, TimeSpan.FromSeconds(10), cancellationToken);

            // Test read
            var retrievedValue = await _cacheService.GetAsync<string>(TestKey, cancellationToken);

            if (retrievedValue != testValue)
            {
                return HealthCheckResult.Degraded(
                    "Cache read/write mismatch",
                    data: new Dictionary<string, object>
                    {
                        ["Expected"] = testValue,
                        ["Actual"] = retrievedValue ?? "null"
                    });
            }

            // Test delete
            await _cacheService.RemoveAsync(TestKey, cancellationToken);

            return HealthCheckResult.Healthy(
                "Cache is operational",
                data: new Dictionary<string, object>
                {
                    ["TestKey"] = TestKey,
                    ["CheckedAt"] = DateTime.UtcNow
                });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Cache is unavailable",
                exception: ex,
                data: new Dictionary<string, object>
                {
                    ["ErrorMessage"] = ex.Message
                });
        }
    }
}

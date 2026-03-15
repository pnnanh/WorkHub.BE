using Infrastructure.Observability;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace WebApi.HealthChecks;

/// <summary>
/// Reports application health based on the server-error rate tracked by <see cref="IMetricsService"/>,
/// acting as a lightweight circuit-breaker indicator.
/// Degraded  when 5xx error rate exceeds 10 % of total requests.
/// Unhealthy when 5xx error rate exceeds 50 % of total requests.
/// </summary>
public sealed class CircuitBreakerHealthCheck : IHealthCheck
{
    private const double DegradedThresholdPct = 10.0;
    private const double UnhealthyThresholdPct = 50.0;

    private readonly IMetricsService _metricsService;

    public CircuitBreakerHealthCheck(IMetricsService metricsService)
    {
        _metricsService = metricsService;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var summary = _metricsService.GetSummary();

        if (summary.TotalRequests == 0)
            return Task.FromResult(HealthCheckResult.Healthy("No requests recorded yet"));

        var serverErrors = summary.EndpointMetrics.Values.Sum(e => e.ServerErrorCount);
        var errorRatePct = (double)serverErrors / summary.TotalRequests * 100;

        var data = new Dictionary<string, object>
        {
            { "totalRequests", summary.TotalRequests },
            { "serverErrors", serverErrors },
            { "serverErrorRatePct", Math.Round(errorRatePct, 2) },
            { "degradedThresholdPct", DegradedThresholdPct },
            { "unhealthyThresholdPct", UnhealthyThresholdPct }
        };

        if (errorRatePct >= UnhealthyThresholdPct)
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"Server error rate {errorRatePct:F1}% ≥ unhealthy threshold {UnhealthyThresholdPct}%",
                data: data));

        if (errorRatePct >= DegradedThresholdPct)
            return Task.FromResult(HealthCheckResult.Degraded(
                $"Server error rate {errorRatePct:F1}% ≥ degraded threshold {DegradedThresholdPct}%",
                data: data));

        return Task.FromResult(HealthCheckResult.Healthy(
            $"Server error rate {errorRatePct:F1}% is within normal bounds", data));
    }
}

using Infrastructure.Observability;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/metrics")]
[Authorize] // Protect metrics endpoint
public class MetricsController : ControllerBase
{
    private readonly IMetricsService _metricsService;

    public MetricsController(IMetricsService metricsService)
    {
        _metricsService = metricsService;
    }

    /// <summary>
    /// Get application metrics summary
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(MetricsSummary), StatusCodes.Status200OK)]
    public IActionResult GetMetrics()
    {
        var summary = _metricsService.GetSummary();
        return Ok(summary);
    }
}

using Infrastructure.Observability;
using Microsoft.AspNetCore.Http;
using System.Diagnostics;

namespace WebApi.Middlewares;

/// <summary>
/// Middleware to collect request metrics
/// </summary>
public sealed class MetricsMiddleware
{
    private readonly RequestDelegate _next;

    public MetricsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IMetricsService metricsService)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            var endpoint = $"{context.Request.Method} {context.Request.Path}";
            var statusCode = context.Response.StatusCode;
            var duration = stopwatch.ElapsedMilliseconds;

            metricsService.RecordRequest(endpoint, statusCode, duration);
        }
    }
}

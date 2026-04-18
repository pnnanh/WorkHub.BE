namespace WebApi.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddWorkHubHealthChecks(this IServiceCollection services)
    {
        services.AddHttpClient();

        services.AddHealthChecks()
            .AddCheck<WebApi.HealthChecks.OutboxHealthCheck>("outbox", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.CacheHealthCheck>("cache", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.RateLimitHealthCheck>("ratelimit", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.RabbitMqHealthCheck>("rabbitmq", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.SendGridHealthCheck>("sendgrid", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.ElasticsearchHealthCheck>("elasticsearch", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.DatabaseConnectionPoolHealthCheck>("database-pool", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.ReadReplicaHealthCheck>("read-replica", tags: new[] { "ready" })
            .AddCheck<WebApi.HealthChecks.CircuitBreakerHealthCheck>("circuit-breaker", tags: new[] { "ready" });

        return services;
    }

    public static IEndpointRouteBuilder MapWorkHubHealthChecks(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                var result = System.Text.Json.JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(e => new
                    {
                        name = e.Key,
                        status = e.Value.Status.ToString(),
                        description = e.Value.Description,
                        duration = e.Value.Duration.TotalMilliseconds,
                        // Avoid serializing complex runtime objects from health checks.
                        data = e.Value.Data.ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value?.ToString())
                    }),
                    totalDuration = report.TotalDuration.TotalMilliseconds
                });
                await context.Response.WriteAsync(result);
            }
        });

        // Liveness probe — returns 200 if the process is alive
        app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = _ => false
        });

        // Readiness probe — runs all checks tagged "ready"
        app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });

        app.MapHealthChecks("/health/outbox", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => string.Equals(check.Name, "outbox", StringComparison.OrdinalIgnoreCase)
        });

        return app;
    }
}

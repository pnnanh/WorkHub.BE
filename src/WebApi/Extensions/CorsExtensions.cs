namespace WebApi.Extensions;

public static class CorsExtensions
{
    public static IServiceCollection AddCorsOptions(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var corsProductionOrigins = configuration
            .GetSection("Cors:ProductionOrigins").Get<string[]>() ?? [];
        var corsDevelopmentOrigins = configuration
            .GetSection("Cors:DevelopmentOrigins").Get<string[]>() ?? [];

        if (environment.IsProduction() && corsProductionOrigins.Length == 0)
            throw new InvalidOperationException(
                "Cors:ProductionOrigins must be configured in production. " +
                "Set via environment variable: Cors__ProductionOrigins__0=https://yourdomain.com");

        var exposedHeaders = new[] { "X-Total-Count", "X-Page-Number", "X-Page-Size" };

        services.AddCors(options =>
        {
            options.AddPolicy("Production", policy =>
            {
                policy
                    .WithOrigins(corsProductionOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials()
                    .WithExposedHeaders(exposedHeaders);
            });

            options.AddPolicy("Development", policy =>
            {
                policy
                    .WithOrigins(corsDevelopmentOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials()
                    .WithExposedHeaders(exposedHeaders);
            });

            options.DefaultPolicyName = environment.IsProduction() ? "Production" : "Development";
        });

        return services;
    }
}

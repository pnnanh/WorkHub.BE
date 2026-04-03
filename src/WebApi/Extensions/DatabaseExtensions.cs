using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using ErrorCodes = BuildingBlocks.Results.ErrorCodes;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddOutboxDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(ErrorCodes.ConfigurationDefaultConnectionMissing);

        // Register factory (required by OutboxInterceptor which runs inside SaveChanges)
        services.AddDbContextFactory<OutboxDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "outbox");
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        // Resolve scoped DbContext via the factory — avoids a second AddDbContext registration
        services.AddScoped<OutboxDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<OutboxDbContext>>().CreateDbContext());

        // Expose as DbContext for services that depend on the base type (e.g. IdempotencyStore)
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<OutboxDbContext>());

        // OutboxInterceptor is scoped per request so it can access IHttpContextAccessor
        services.AddScoped<OutboxInterceptor>();

        return services;
    }
}

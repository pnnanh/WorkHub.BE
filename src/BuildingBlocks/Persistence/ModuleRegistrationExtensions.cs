using FluentValidation;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Persistence;

public static class ModuleRegistrationExtensions
{
    public static IServiceCollection AddModuleDbContext<TContext, TUnitOfWork>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schema)
        where TContext : DbContext, TUnitOfWork
        where TUnitOfWork : class
    {
        services.AddDbContext<TContext>((sp, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(ErrorCodes.ConfigurationDefaultConnectionMissing);
            var interceptor = sp.GetRequiredService<OutboxInterceptor>();
            options.UseSqlServer(
                connectionString,
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", schema);
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                })
            .AddInterceptors(interceptor);
        });

        services.AddScoped<TUnitOfWork>(sp =>
            sp.GetRequiredService<TContext>());

        return services;
    }

    public static IServiceCollection AddModuleCqrs<TMarker>(
        this IServiceCollection services)
    {
        var assembly = typeof(TMarker).Assembly;

        services.AddValidatorsFromAssembly(assembly);

        // Register custom CQRS/domain handler interfaces for in-house dispatcher resolution.
        services.RegisterCustomMediatorAbstractionsFromAssemblies(assembly);

        return services;
    }
}

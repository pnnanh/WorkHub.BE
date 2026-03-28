using AuditLog.Application.ReadStores;
using AuditLog.Domain.Repositories;
using AuditLog.Infrastructure.EF;
using AuditLog.Infrastructure.ReadStores;
using AuditLog.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AuditLog.API;

public static class AuditLogModule
{
    public static IServiceCollection AddAuditLogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<AuditLogDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "auditlog");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<AuditLogDbContext>());

        // Add Repositories
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Add ReadStores
        services.AddScoped<IAuditLogReadStore, AuditLogReadStore>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.LogAction.LogActionCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.LogAction.LogActionCommand).Assembly);

        return services;
    }
}

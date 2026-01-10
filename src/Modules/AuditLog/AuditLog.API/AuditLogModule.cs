using AuditLog.Domain.Repositories;
using AuditLog.Infrastructure.EF;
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
                b => b.MigrationsHistoryTable("__EFMigrationsHistory", "auditlog")));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<AuditLogDbContext>());

        // Add Repositories
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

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

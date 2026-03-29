using AuditLog.Application;
using AuditLog.Application.ReadStores;
using AuditLog.Domain.Repositories;
using AuditLog.Infrastructure.EF;
using AuditLog.Infrastructure.ReadStores;
using AuditLog.Infrastructure.Repositories;
using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AuditLog.API;

public static class AuditLogModule
{
    public static IServiceCollection AddAuditLogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<AuditLogDbContext, IAuditLogUnitOfWork>(configuration, "auditlog");

        // Repositories
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Read Stores
        services.AddScoped<IAuditLogReadStore, AuditLogReadStore>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<AuditLogApplicationMarker>();

        return services;
    }
}


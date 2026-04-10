using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Organization.Application;
using Organization.Application.ReadStores;
using Organization.Application.Services;
using Organization.Domain.Repositories;
using Organization.Infrastructure.EF;
using Organization.Infrastructure.ReadStores;
using Organization.Infrastructure.Repositories;
using Organization.Infrastructure.Services;
using SharedKernel.Interfaces;

namespace Organization.API;

public static class OrganizationModule
{
    public static IServiceCollection AddOrganizationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<OrganizationDbContext, IOrganizationUnitOfWork>(configuration, "organization");

        // Repositories
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();

        // Read Stores
        services.AddScoped<IOrganizationReadStore, OrganizationReadStore>();

        // Services
        services.AddScoped<IOrganizationUserLookupService, OrganizationUserLookupService>();
        services.AddScoped<IOrganizationMembershipIntegrationService, OrganizationMembershipIntegrationService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<OrganizationApplicationMarker>();

        return services;
    }
}


using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teams.Application;
using Teams.Application.ReadStores;
using Teams.Application.Services;
using Teams.Domain.Repositories;
using Teams.Infrastructure.EF;
using Teams.Infrastructure.ReadStores;
using Teams.Infrastructure.Repositories;
using Teams.Infrastructure.Services;
using SharedKernel.Interfaces;

namespace Teams.API;

public static class TeamsModule
{
    public static IServiceCollection AddTeamsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<TeamsDbContext, ITeamsUnitOfWork>(configuration, "teams");

        // Repositories
        services.AddScoped<ITeamRepository, TeamRepository>();

        // Read Stores
        services.AddScoped<ITeamsReadStore, TeamsReadStore>();

        // Services
        services.AddScoped<ITeamMembershipLookupService, TeamMembershipLookupService>();
        services.AddScoped<ITeamStatisticsIntegrationService, TeamStatisticsIntegrationService>();
        services.AddScoped<ITeamMembershipIntegrationService, TeamMembershipIntegrationService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<TeamsApplicationMarker>();

        return services;
    }
}



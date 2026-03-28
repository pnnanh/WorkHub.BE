using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Teams.Application.ReadStores;
using Teams.Application.Services;
using Teams.Domain.Repositories;
using Teams.Infrastructure.EF;
using Teams.Infrastructure.ReadStores;
using Teams.Infrastructure.Repositories;
using Teams.Infrastructure.Services;

namespace Teams.API;

public static class TeamsModule
{
    public static IServiceCollection AddTeamsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateTeam.CreateTeamCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateTeam.CreateTeamCommand).Assembly);

        // Add DbContext
        services.AddDbContext<TeamsDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found");
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null));
        });

        // Add Repositories
        services.AddScoped<ITeamRepository, TeamRepository>();

        // Add Read Stores (consolidated)
        services.AddScoped<ITeamsReadStore, TeamsReadStore>();

        // Add Team Membership Lookup Service
        services.AddScoped<ITeamMembershipLookupService, TeamMembershipLookupService>();

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<TeamsDbContext>());

        return services;
    }
}


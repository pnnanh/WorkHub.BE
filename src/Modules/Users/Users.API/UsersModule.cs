using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Users.Application;
using Users.Application.ReadStores;
using Users.Domain.Repositories;
using Users.Infrastructure.EF;
using Users.Infrastructure.ReadStores;
using Users.Infrastructure.Repositories;
using Users.Infrastructure.Services;
using SharedKernel.Interfaces;

namespace Users.API;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<UsersDbContext, IUsersUnitOfWork>(configuration, "users");

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();

        // Read Stores
        services.AddScoped<IUsersReadStore, UsersReadStore>();
        services.AddScoped<IUserPreferencesStore, UserPreferencesStore>();

        // Integration Services
        services.AddScoped<IUserIdentityIntegrationService, UserIdentityIntegrationService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<UsersApplicationMarker>();

        return services;
    }
}


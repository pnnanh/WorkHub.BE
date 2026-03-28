using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Organization.Application.ReadStores;
using Organization.Application.Services;
using Organization.Domain.Repositories;
using Organization.Infrastructure.EF;
using Organization.Infrastructure.ReadStores;
using Organization.Infrastructure.Repositories;
using Organization.Infrastructure.Services;

namespace Organization.API;

public static class OrganizationModule
{
    public static IServiceCollection AddOrganizationModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.CreateOrganization.CreateOrganizationCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.CreateOrganization.CreateOrganizationCommand).Assembly);

        // Add DbContext
        services.AddDbContext<OrganizationDbContext>(options =>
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
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        
        // Add Read Stores
        services.AddScoped<IOrganizationReadStore, OrganizationReadStore>();

        // Add lookup services
        services.AddScoped<IOrganizationUserLookupService, OrganizationUserLookupService>();

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp => 
            sp.GetRequiredService<OrganizationDbContext>());

        return services;
    }
}

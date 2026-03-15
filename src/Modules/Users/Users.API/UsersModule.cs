using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Users.Application.ReadStores;
using Users.Domain.Repositories;
using Users.Infrastructure.EF;
using Users.Infrastructure.ReadStores;
using Users.Infrastructure.Repositories;

namespace Users.API;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDbContext<UsersDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "users");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUsersReadStore, UsersReadStore>();

        // MediatR handlers from Users.Application
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(Users.Application.UsersApplicationMarker).Assembly));

        // FluentValidation
        services.AddValidatorsFromAssembly(typeof(Users.Application.UsersApplicationMarker).Assembly);

        return services;
    }
}

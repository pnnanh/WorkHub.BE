using Auth.Application;
using Auth.Application.Services;
using Auth.Domain.Repositories;
using Auth.Infrastructure.EF;
using Auth.Infrastructure.Repositories;
using Auth.Infrastructure.Services;
using BuildingBlocks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Auth.API;

public static class AuthModule
{
    public static IServiceCollection AddAuthModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<AuthDbContext, IAuthUnitOfWork>(configuration, "auth");

        // Repositories
        services.AddScoped<ILoginAttemptRepository, LoginAttemptRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        // Services
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IAuthUserLookupService, AuthUserLookupService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<AuthApplicationMarker>();

        return services;
    }
}



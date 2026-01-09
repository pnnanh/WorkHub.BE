using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel.Interfaces;

namespace Infrastructure;

public static class InfrastructureModule
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        // Add HttpContextAccessor
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

        // Add CurrentUserService
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
}

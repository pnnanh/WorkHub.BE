using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using Infrastructure.Caching;
using Infrastructure.Email;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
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

        // PLAN A: Register OutboxInterceptor globally (used by all module DbContexts)
        services.AddSingleton<OutboxInterceptor>();
        
        // Register Outbox infrastructure
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<OutboxProcessor>();
        
        // PLAN B: Register Idempotency infrastructure (for event consumers)
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        
        // Register caching services
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();

        // Register email services
        services.AddSingleton<IEmailTemplateService, EmailTemplateService>();
        services.AddScoped<IEmailService, SmtpEmailService>();

        return services;
    }
}



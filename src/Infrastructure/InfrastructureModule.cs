using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using Infrastructure.Analytics;
using Infrastructure.Caching;
using Infrastructure.Email;
using Infrastructure.Observability;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Search;
using Infrastructure.Security;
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

        // NOTE: OutboxDbContext and OutboxInterceptor are now registered in WebApi/Program.cs
        // to avoid circular dependencies and configuration issues
        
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

        // Register security services
        services.AddSingleton<ITokenBlacklistService, TokenBlacklistService>();

        // Register observability services
        services.AddSingleton<IMetricsService, MetricsService>();

        // Register advanced features
        services.AddScoped<ISearchService, SearchService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        return services;
    }
}



using BuildingBlocks.Idempotency;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using Infrastructure.Analytics;
using Infrastructure.Caching;
using Infrastructure.Email;
using Infrastructure.Messaging;
using Infrastructure.Observability;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.RateLimiting;
using Infrastructure.Search;
using Infrastructure.Security;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using SharedKernel.Interfaces;
using StackExchange.Redis;

namespace Infrastructure;

public static class InfrastructureModule
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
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

        // Register Scheduled Jobs repository (same schema as Outbox)
        services.AddScoped<BuildingBlocks.ScheduledJobs.IScheduledJobRepository, ScheduledJobRepository>();
        
        // PLAN B: Register Idempotency infrastructure (for event consumers)
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        
        // Register caching services (conditionally based on Redis availability)
        var redisConnection = configuration.GetConnectionString("Redis");
        var hasRedis = !string.IsNullOrEmpty(redisConnection);

        if (hasRedis)
        {
            services.AddSingleton<ICacheService, RedisCacheService>();
            services.AddSingleton<ITaggedCacheService, RedisTaggedCacheService>();
            services.AddSingleton<ICacheInvalidationPublisher, RedisCacheInvalidationPublisher>();
            
            // Register real-time services (SignalR connection tracking, SSE)
            services.AddSingleton<Realtime.IConnectionTracker, Realtime.RedisConnectionTracker>();
            services.AddSingleton<Realtime.INotificationPushService, Realtime.RedisNotificationPushService>();
        }
        else
        {
            // Fallback to in-memory cache implementations
            services.AddSingleton<ICacheService, InMemoryCacheService>();
            services.AddSingleton<ITaggedCacheService, InMemoryTaggedCacheService>();
            services.AddSingleton<ICacheInvalidationPublisher, NoOpCacheInvalidationPublisher>();
            
            // Note: Real-time services require Redis, no in-memory fallback
            // If Redis is not available, real-time features will not work
        }

        services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();

        // Register email services
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddSingleton<IEmailTemplateService, EmailTemplateService>();
        
        // Register email service based on provider configuration
        var emailOptions = configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>();
        if (emailOptions?.Provider == EmailProvider.SendGrid)
        {
            services.AddScoped<ITemplatedEmailService, SendGridEmailService>();
        }
        
        // Keep legacy SMTP service for backward compatibility
        services.AddScoped<IEmailService, SmtpEmailService>();

        // Register security services
        services.AddSingleton<ITokenBlacklistService, TokenBlacklistService>();

        // Register observability services
        services.AddSingleton<IMetricsService, MetricsService>();

        // Register advanced features
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        return services;
    }

    /// <summary>
    /// Add distributed rate limiting using Redis
    /// </summary>
    public static IServiceCollection AddDistributedRateLimiting(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        services.Configure<DistributedRateLimitOptions>(
            configuration.GetSection(DistributedRateLimitOptions.SectionName));

        // Try to get existing Redis connection, or create new one
        services.AddSingleton<IDistributedRateLimiter>(sp =>
        {
            var redis = sp.GetService<IConnectionMultiplexer>();
            if (redis == null)
            {
                var redisConnection = configuration.GetConnectionString("Redis");
                if (!string.IsNullOrEmpty(redisConnection))
                {
                    redis = ConnectionMultiplexer.Connect(redisConnection);
                }
                else
                {
                    throw new InvalidOperationException(
                        "Redis connection string is required for distributed rate limiting");
                }
            }

            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisRateLimiter>>();
            return new RedisRateLimiter(redis, logger);
        });

        return services;
    }

    /// <summary>
    /// Add RabbitMQ messaging infrastructure with consumers
    /// </summary>
    public static IServiceCollection AddRabbitMqMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(
            configuration.GetSection(RabbitMqOptions.SectionName));

        var options = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
            ?? new RabbitMqOptions();

        // Create RabbitMQ connection factory
        var factory = new ConnectionFactory();

        if (!string.IsNullOrEmpty(options.ConnectionString))
        {
            factory.Uri = new Uri(options.ConnectionString);
        }
        else
        {
            factory.HostName = options.HostName;
            factory.Port = options.Port;
            factory.UserName = options.UserName;
            factory.Password = options.Password;
            factory.VirtualHost = options.VirtualHost;
        }

        // Configure automatic recovery
        factory.AutomaticRecoveryEnabled = true;
        factory.NetworkRecoveryInterval = TimeSpan.FromSeconds(10);
        factory.TopologyRecoveryEnabled = true;

        // Register connection as singleton
        services.AddSingleton<IConnection>(sp =>
        {
            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });

        // Register message bus
        services.AddSingleton<IMessageBus, RabbitMqMessageBus>();

        // Register domain event publisher
        services.AddSingleton<Messaging.IDomainEventPublisher, Messaging.RabbitMqDomainEventPublisher>();

        // Register message consumers
        services.AddScoped<IMessageConsumer<Messaging.Events.SendNotificationEvent>, Messaging.Consumers.SendNotificationConsumer>();
        services.AddScoped<IMessageConsumer<Messaging.Events.SendBatchNotificationEvent>, Messaging.Consumers.SendBatchNotificationConsumer>();
        services.AddScoped<IMessageConsumer<Messaging.Events.SendEmailEvent>, Messaging.Consumers.SendEmailConsumer>();
        services.AddScoped<IMessageConsumer<Messaging.Events.SendTemplatedEmailEvent>, Messaging.Consumers.SendTemplatedEmailConsumer>();
        services.AddScoped<IMessageConsumer<Messaging.Events.SendBulkEmailEvent>, Messaging.Consumers.SendBulkEmailConsumer>();

        return services;
    }

    /// <summary>
    /// Add RabbitMQ consumer background services
    /// Call this in the Worker Service project
    /// </summary>
    public static IServiceCollection AddRabbitMqConsumers(this IServiceCollection services)
    {
        // Register background services for consuming messages
        services.AddHostedService<Messaging.RabbitMqConsumerService<Messaging.Events.SendNotificationEvent>>();
        services.AddHostedService<Messaging.RabbitMqConsumerService<Messaging.Events.SendBatchNotificationEvent>>();
        services.AddHostedService<Messaging.RabbitMqConsumerService<Messaging.Events.SendEmailEvent>>();
        services.AddHostedService<Messaging.RabbitMqConsumerService<Messaging.Events.SendTemplatedEmailEvent>>();
        services.AddHostedService<Messaging.RabbitMqConsumerService<Messaging.Events.SendBulkEmailEvent>>();

        return services;
    }

    /// <summary>
    /// Add read replica support for database operations
    /// </summary>
    public static IServiceCollection AddReadReplicaSupport(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<Persistence.ReadReplicaOptions>(
            configuration.GetSection(Persistence.ReadReplicaOptions.SectionName));

        // Register connection router
        services.AddSingleton<Persistence.IConnectionRouter, Persistence.ConnectionRouter>();

        return services;
    }

    /// <summary>
    /// Add scheduled job scheduling service (used by API/Application layers)
    /// Note: The processing is done in WorkHub.OutboxWorker
    /// </summary>
    public static IServiceCollection AddScheduledJobScheduling(
        this IServiceCollection services)
    {
        // Register job scheduling service for use by API/Application layers
        services.AddScoped<BackgroundJobs.IJobSchedulingService, BackgroundJobs.JobSchedulingService>();

        return services;
    }

    /// <summary>
    /// Add search services (Elasticsearch when configured, in-memory fallback otherwise)
    /// </summary>
    public static IServiceCollection AddSearchServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ElasticSearchOptions>(
            configuration.GetSection(ElasticSearchOptions.SectionName));

        var options = configuration.GetSection(ElasticSearchOptions.SectionName)
            .Get<ElasticSearchOptions>() ?? new ElasticSearchOptions();

        if (options.Enabled && !string.IsNullOrWhiteSpace(options.Uri))
        {
            services.AddSingleton<ISearchService, ElasticSearchService>();
        }
        else
        {
            services.AddSingleton<ISearchService, SearchService>();
        }

        return services;
    }
}




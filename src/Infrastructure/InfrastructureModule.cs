using BuildingBlocks.Idempotency;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using BuildingBlocks.Domain;
using Infrastructure.Caching;
using Infrastructure.Realtime;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Messaging;
using Infrastructure.Observability;
using Infrastructure.Outbox.Admin.Operations;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.RateLimiting;
using Infrastructure.Search;
using Infrastructure.Security;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SharedKernel.Application;
using SharedKernel.Infrastructure;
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
        services.AddScoped<IOrganizationContext, OrganizationContext>();
        services.AddScoped<ISystemGuardContext, SystemGuardContext>();

        // Prevent concurrent schedule mutations (calendar/meeting) per user
        services.AddSingleton<IUserScheduleLockService, UserScheduleLockService>();

        // Provide a single source of current UTC time across modules.
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        // NOTE: OutboxDbContext and OutboxInterceptor are now registered in WebApi/Program.cs
        // to avoid circular dependencies and configuration issues
        
        // Register Outbox infrastructure
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<OutboxProcessor>();
        services.AddSingleton<IDeadLetterRetryOperationTracker, InMemoryDeadLetterRetryOperationTracker>();
        services.AddSingleton<DeadLetterRetryOperationProcessor>();

        RegisterMediatorMigrationServices(services, configuration);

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
            services.AddSingleton<IConnectionTracker, Realtime.RedisConnectionTracker>();
            services.AddSingleton<IUserPresenceService, RedisUserPresenceService>();
            services.AddSingleton<Realtime.INotificationPushService, Realtime.RedisNotificationPushService>();
        }
        else
        {
            // Fallback to in-memory cache implementations
            services.AddSingleton<ICacheService, InMemoryCacheService>();
            services.AddSingleton<ITaggedCacheService, InMemoryTaggedCacheService>();
            services.AddSingleton<ICacheInvalidationPublisher, NoOpCacheInvalidationPublisher>();

            // Fallback tracker allows DI graph to remain valid without Redis.
            services.AddSingleton<IConnectionTracker, Realtime.NoOpConnectionTracker>();
            services.AddSingleton<IUserPresenceService, Realtime.NoOpUserPresenceService>();
        }

        services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();

        // Register application-wide settings
        services.Configure<ApplicationSettings>(configuration.GetSection(ApplicationSettings.SectionName));

        // Register Infrastructure domain event handlers (email senders, etc.)
        services.RegisterCustomMediatorAbstractionsFromAssemblies(typeof(InfrastructureModule).Assembly);

        // Register email services
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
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
        services.AddSingleton<SharedKernel.Application.ITokenRevocationService>(sp =>
            (TokenBlacklistService)sp.GetRequiredService<ITokenBlacklistService>());

        // Register entity access checker for file access control
        services.AddScoped<IEntityAccessChecker, CompositeEntityAccessChecker>();
        services.AddScoped<SharedKernel.Authorization.IResourcePermissionService, ResourcePermissionService>();

        // Register observability services
        services.AddSingleton<WorkHubInstrumentation>();
        services.AddSingleton<IMetricsService, MetricsService>();

        // Register runtime feature flags
        services.AddSingleton<IFeatureFlagService, FeatureFlagService>();
        services.AddSingleton<IPermissionCacheInvalidationService, PermissionCacheInvalidationService>();
        services.AddSingleton<IMembershipCache, MembershipCache>();

        return services;
    }

    /// <summary>
    /// Registers shared caching and email infrastructure for the OutboxWorker.
    /// Mirrors the relevant subset of <see cref="AddInfrastructureServices"/> without
    /// WebApi-specific services (HttpContext, Realtime, security, etc.).
    /// </summary>
    public static IServiceCollection AddWorkerInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "WorkHub:";
            });

            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var opts = ConfigurationOptions.Parse(redisConnection);
                opts.ReconnectRetryPolicy = new ExponentialRetry(
                    deltaBackOffMilliseconds: 5_000,
                    maxDeltaBackOffMilliseconds: 60_000);
                return ConnectionMultiplexer.Connect(opts);
            });

            services.AddSingleton<ICacheService, RedisCacheService>();
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.AddSingleton<IEmailTemplateService, EmailTemplateService>();
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        RegisterMediatorMigrationServices(services, configuration);

        return services;
    }

    private static void RegisterMediatorMigrationServices(
        IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MediatorMigrationOptions>(
            configuration.GetSection(MediatorMigrationOptions.SectionName));

        services.AddSingleton<IMediatorMigrationTelemetry, MediatorMigrationTelemetry>();

        services.AddScoped<DefaultRequestSenderAdapter>();
        services.AddScoped<CustomRequestSender>();
        services.AddScoped<DualRunRequestSender>();

        services.AddScoped<DefaultEventPublisherAdapter>();
        services.AddScoped<CustomEventPublisher>();

        services.AddScoped<IRequestSender>(sp =>
        {
            var options = sp.GetRequiredService<IOptionsSnapshot<MediatorMigrationOptions>>().Value;

            return options.Mode.ToLowerInvariant() switch
            {
                "custom" => sp.GetRequiredService<CustomRequestSender>(),
                "dualrun" => sp.GetRequiredService<DualRunRequestSender>(),
                _ => sp.GetRequiredService<DefaultRequestSenderAdapter>()
            };
        });

        services.AddScoped<IEventPublisher>(sp =>
        {
            var options = sp.GetRequiredService<IOptionsSnapshot<MediatorMigrationOptions>>().Value;

            // Event dual-run is intentionally disabled to avoid duplicate side effects.
            return options.Mode.Equals("custom", StringComparison.OrdinalIgnoreCase)
                ? sp.GetRequiredService<CustomEventPublisher>()
                : sp.GetRequiredService<DefaultEventPublisherAdapter>();
        });
    }

    /// <summary>
    /// Add distributed rate limiting using Redis
    /// If Redis is not available, registers an in-memory fallback limiter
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
                    try
                    {
                        redis = ConnectionMultiplexer.Connect(redisConnection);
                    }
                    catch (Exception ex)
                    {
                        var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<NoOpRateLimiter>>();
                        logger.LogWarning(ex, "Failed to connect to Redis for rate limiting. Using in-memory fallback limiter.");
                        return new NoOpRateLimiter();
                    }
                }
                else
                {
                    var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<NoOpRateLimiter>>();
                    logger.LogWarning("Redis connection string is not configured. Using in-memory fallback limiter.");
                    return new NoOpRateLimiter();
                }
            }

            var redisLogger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisRateLimiter>>();
            return new RedisRateLimiter(redis, redisLogger);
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

        // Skip RabbitMQ registration if disabled
        if (!options.Enabled)
        {
            return services;
        }

        services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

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
            services.AddSingleton<ISearchIndexService, ElasticSearchIndexService>();
        }
        else
        {
            services.AddSingleton<ISearchService, SearchService>();
            // Provide a no-op ISearchIndexService when ES is disabled
            services.AddSingleton<ISearchIndexService, ElasticSearchIndexService>();
        }

        // L-14: failure store (in-memory — swap for a persistent store in production)
        services.AddSingleton<ISearchIndexFailureStore, InMemorySearchIndexFailureStore>();

        return services;
    }
}




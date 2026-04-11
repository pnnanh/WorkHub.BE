using BuildingBlocks.Idempotency;
using BuildingBlocks.Messaging;
using BuildingBlocks.Outbox;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using BuildingBlocks.Domain;
using Infrastructure.Caching;
using Infrastructure.Configuration;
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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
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

        // Provide a single source of current UTC time across modules.
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        // NOTE: OutboxDbContext and OutboxInterceptor are now registered in WebApi/Program.cs
        // to avoid circular dependencies and configuration issues
        
        // Register Outbox infrastructure
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<OutboxProcessor>();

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

        // Register observability services
        services.AddSingleton<WorkHubInstrumentation>();
        services.AddSingleton<IMetricsService, MetricsService>();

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

        // Register connection as singleton with lazy initialization and retry logic
        services.AddSingleton<IConnection>(sp =>
        {
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<IConnection>>();
            
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    logger.LogInformation("Attempting to connect to RabbitMQ (attempt {Attempt}/3)...", attempt);
                    var connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
                    logger.LogInformation("Successfully connected to RabbitMQ at {HostName}:{Port}", 
                        factory.HostName, factory.Port);
                    return connection;
                }
                catch (Exception ex) when (attempt < 3)
                {
                    logger.LogWarning(ex, "Failed to connect to RabbitMQ (attempt {Attempt}/3). Retrying in 2 seconds...", attempt);
                    Thread.Sleep(2000);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to connect to RabbitMQ after 3 attempts. " +
                        "RabbitMQ messaging will not be available. " +
                        "Please ensure RabbitMQ is running or disable RabbitMQ in configuration.");
                    throw new InvalidOperationException(ErrorCodes.MessagingRabbitMqConnectionFailed, ex);
                }
            }
            
            throw new InvalidOperationException(ErrorCodes.MessagingRabbitMqConnectionFailed);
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




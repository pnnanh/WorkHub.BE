using BuildingBlocks.Outbox;
using BuildingBlocks.ScheduledJobs;
using Infrastructure;
using Infrastructure.Caching;
using Infrastructure.Email;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using StackExchange.Redis;
using WorkHub.OutboxWorker.BackgroundServices;
using WorkHub.OutboxWorker.Handlers;
using WorkHub.OutboxWorker.Services;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/outbox-worker-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting WorkHub Outbox Worker Service");

    var builder = Host.CreateApplicationBuilder(args);

    // Logging
    builder.Services.AddSerilog();

    // DbContext: dedicated OutboxDbContext (module-agnostic)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection not configured");

    builder.Services.AddDbContext<OutboxDbContext>(options =>
    {
        options.UseSqlServer(connectionString);
    });

    // Provide generic DbContext for repository
    builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<OutboxDbContext>());

    // MediatR: register only application assemblies via markers (domain event consumers)
    var assemblies = new[]
    {
        typeof(Auth.Application.AuthApplicationMarker).Assembly,
        typeof(Users.Application.UsersApplicationMarker).Assembly,
        typeof(Organization.Application.OrganizationApplicationMarker).Assembly,
        typeof(Teams.Application.TeamsApplicationMarker).Assembly,
        typeof(Tasks.Application.TasksApplicationMarker).Assembly,
        typeof(Calendar.Application.CalendarApplicationMarker).Assembly,
        typeof(Meetings.Application.MeetingsApplicationMarker).Assembly,
        typeof(Chat.Application.ChatApplicationMarker).Assembly,
        typeof(Notifications.Application.NotificationsApplicationMarker).Assembly,
        typeof(FileStorage.Application.FileStorageApplicationMarker).Assembly,
        typeof(AuditLog.Application.AuditLogApplicationMarker).Assembly,
    };

    builder.Services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssemblies(assemblies);
    });

    // Outbox infrastructure
    builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
    builder.Services.AddScoped<OutboxProcessor>();
    builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection(OutboxOptions.SectionName));

    // Scheduled Jobs infrastructure (similar pattern to Outbox)
    builder.Services.Configure<ScheduledJobOptions>(builder.Configuration.GetSection(ScheduledJobOptions.SectionName));
    builder.Services.AddScoped<IScheduledJobRepository, ScheduledJobRepository>();
    builder.Services.AddScoped<ScheduledJobProcessor>();
    
    // Scheduled Job Handlers
    builder.Services.AddScoped<IScheduledJobHandler, TaskReminderHandler>();
    builder.Services.AddScoped<IScheduledJobHandler, MeetingReminderHandler>();

    // Background job services (legacy - can be migrated to scheduled jobs)
    builder.Services.AddScoped<IReminderService, ReminderService>();
    builder.Services.AddScoped<ICleanupService, CleanupService>();

    // Redis and caching services (required for some consumers)
    var redisConnection = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrEmpty(redisConnection))
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "WorkHub:";
        });

        builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var configuration = ConfigurationOptions.Parse(redisConnection);
            return ConnectionMultiplexer.Connect(configuration);
        });

        builder.Services.AddSingleton<ICacheService, RedisCacheService>();
    }
    else
    {
        builder.Services.AddDistributedMemoryCache();
    }

    // Email services (required for email consumers and scheduled job handlers)
    builder.Services.AddSingleton<IEmailTemplateService, EmailTemplateService>();
    builder.Services.AddScoped<IEmailService, SmtpEmailService>();

    // RabbitMQ messaging infrastructure and consumers
    var rabbitMqOptions = builder.Configuration.GetSection("RabbitMQ").Get<Infrastructure.Messaging.RabbitMqOptions>();
    if (rabbitMqOptions?.Enabled == true)
    {
        builder.Services.AddRabbitMqMessaging(builder.Configuration);
        builder.Services.AddRabbitMqConsumers();
        Log.Information("RabbitMQ consumers enabled");
    }
    else
    {
        Log.Warning("RabbitMQ is disabled - message consumers will not be started");
    }

    // Hosted services (Background Services)
    builder.Services.AddHostedService<OutboxBackgroundService>();
    builder.Services.AddHostedService<ScheduledJobBackgroundService>();
    builder.Services.AddHostedService<ReminderBackgroundService>();
    builder.Services.AddHostedService<CleanupBackgroundService>();

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker Service terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

return 0;

using BuildingBlocks.Outbox;
using BuildingBlocks.ScheduledJobs;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Infrastructure;
using Infrastructure.Caching;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Outbox.Admin.Operations;
using Infrastructure.Persistence.Repositories;
using Infrastructure.RateLimiting;
using Infrastructure.Realtime;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;
using SharedKernel.Interfaces;
using System.Reflection;
using Tasks.Domain.Repositories;
using Tasks.Infrastructure.EF;
using Tasks.Infrastructure.Repositories;
using Tasks.Application;
using AuditLog.Infrastructure.EF;
using WorkHub.OutboxWorker.BackgroundServices;
using WorkHub.OutboxWorker.Handlers;
using WorkHub.OutboxWorker.Services;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/outbox-worker-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("Starting WorkHub Outbox Worker Service");

    foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
    {
        try { Assembly.LoadFrom(file); }
        catch { }
    }

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    // ── Sentry APM (wired only when DSN is present) ───────────────────────
    var sentryDsn = builder.Configuration["Sentry:Dsn"] ?? builder.Configuration["Sentry__Dsn"];
    if (!string.IsNullOrWhiteSpace(sentryDsn))
    {
        builder.WebHost.UseSentry(options =>
        {
            options.Dsn = sentryDsn;
            options.Environment = builder.Environment.EnvironmentName;
            options.Release = typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
            options.TracesSampleRate = builder.Configuration.GetValue<double?>("Sentry:TracesSampleRate") ?? 0.1;
            options.AttachStacktrace = true;
            options.SendDefaultPii = false;
            options.MaxBreadcrumbs = 50;
        });
    }

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(ErrorCodes.ConfigurationDefaultConnectionMissing);

    builder.Services.AddDbContext<OutboxDbContext>(options =>
    {
        options.UseSqlServer(connectionString, sqlOptions =>
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null));
    });

    builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<OutboxDbContext>());

    var workerAssemblies = new[]
    {
        Assembly.GetExecutingAssembly(),
        typeof(InfrastructureModule).Assembly
    };

    builder.Services.RegisterCustomMediatorAbstractionsFromAssemblies(workerAssemblies);
    builder.Services.Configure<ApplicationSettings>(builder.Configuration.GetSection(ApplicationSettings.SectionName));

    builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
    builder.Services.AddScoped<OutboxProcessor>();
    builder.Services.AddSingleton<IDeadLetterRetryOperationTracker, InMemoryDeadLetterRetryOperationTracker>();
    builder.Services.AddSingleton<DeadLetterRetryOperationProcessor>();
    builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection(OutboxOptions.SectionName));

    builder.Services.Configure<ScheduledJobOptions>(builder.Configuration.GetSection(ScheduledJobOptions.SectionName));
    builder.Services.AddScoped<IScheduledJobRepository, ScheduledJobRepository>();
    builder.Services.AddScoped<ScheduledJobProcessor>();

    builder.Services.AddScoped<IScheduledJobHandler, TaskReminderHandler>();
    builder.Services.AddScoped<IScheduledJobHandler, MeetingReminderHandler>();
    builder.Services.AddScoped<IScheduledJobHandler, TaskReminderPushNotificationHandler>();
    builder.Services.AddScoped<IScheduledJobHandler, OverdueTaskDetectionHandler>();

    builder.Services.AddScoped<IReminderService, ReminderService>();
    builder.Services.AddScoped<ICleanupService, CleanupService>();
    builder.Services.AddScoped<IRetentionCleanupOrchestrator, RetentionCleanupOrchestrator>();

    // Task module dependencies required by reminder handlers/services.
    builder.Services.AddScoped<IOrganizationContext, OrganizationContext>();
    builder.Services.AddDbContext<TasksDbContext>(options =>
    {
        options.UseSqlServer(connectionString, sqlOptions =>
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null));
    });
    builder.Services.AddScoped<ITaskRepository, TaskRepository>();
    builder.Services.AddScoped<ITasksUnitOfWork>(sp => sp.GetRequiredService<TasksDbContext>());

    // AuditLog module DbContext — required by CleanupService.CleanupOldAuditLogsAsync.
    builder.Services.AddDbContext<AuditLogDbContext>(options =>
    {
        options.UseSqlServer(connectionString, sqlOptions =>
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null));
    });

    // Push notifications require realtime infrastructure; use no-op fallback for worker runtime safety.
    builder.Services.AddSingleton<INotificationPushService, NoOpNotificationPushService>();

    builder.Services.Configure<DataRetentionOptions>(
        builder.Configuration.GetSection(DataRetentionOptions.SectionName));

    builder.Services.AddWorkerInfrastructureServices(builder.Configuration);
    builder.Services.AddDistributedRateLimiting(builder.Configuration);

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

    builder.Services.AddHostedService<OutboxBackgroundService>();
    builder.Services.AddHostedService<ScheduledJobBackgroundService>();
    builder.Services.AddHostedService<ReminderBackgroundService>();
    builder.Services.AddHostedService<CleanupBackgroundService>();

    builder.Services.AddHealthChecks()
        .AddCheck("database", new WorkHub.OutboxWorker.HealthChecks.DatabaseHealthCheck(
            builder.Configuration.GetConnectionString("DefaultConnection")!),
            tags: ["ready"]);

    var app = builder.Build();

    app.MapHealthChecks("/health");

    app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = _ => false
    });

    app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    await app.RunAsync();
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

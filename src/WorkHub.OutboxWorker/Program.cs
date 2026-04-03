using BuildingBlocks.Outbox;
using BuildingBlocks.ScheduledJobs;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Infrastructure;
using Infrastructure.Caching;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System.Reflection;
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

    // Eagerly load all assemblies present in the application directory so that
    // Type.GetType() can resolve domain event types stored in the Outbox by their
    // full namespace-qualified names (e.g. "Users.Domain.Events.UserRegisteredDomainEvent").
    // .NET only loads assemblies on first use, so domain assemblies referenced only
    // transitively may not be in AppDomain when the OutboxProcessor runs.
    foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
    {
        try { Assembly.LoadFrom(file); }
        catch { /* Skip native / already-loaded / incompatible assemblies */ }
    }

    var builder = Host.CreateApplicationBuilder(args);

    // Logging
    builder.Services.AddSerilog();

    // DbContext: dedicated OutboxDbContext (module-agnostic)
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

    // Provide generic DbContext for repository
    builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<OutboxDbContext>());

    // Register handler abstractions from both the worker assembly and the shared Infrastructure
    // assembly (which contains domain event handlers such as email senders).
    var workerAssemblies = new[]
    {
        Assembly.GetExecutingAssembly(),
        typeof(InfrastructureModule).Assembly
    };

    builder.Services.RegisterCustomMediatorAbstractionsFromAssemblies(workerAssemblies);

    // ApplicationSettings is required by infrastructure domain event handlers (e.g. email verification handler).
    builder.Services.Configure<ApplicationSettings>(builder.Configuration.GetSection(ApplicationSettings.SectionName));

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

    // Shared caching and email services
    builder.Services.AddWorkerInfrastructureServices(builder.Configuration);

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


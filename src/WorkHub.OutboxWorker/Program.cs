using BuildingBlocks.Outbox;
using Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Tasks.Infrastructure.EF;
using WorkHub.OutboxWorker;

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

    // Use Serilog
    builder.Services.AddSerilog();

    // Configure DbContext for Outbox access (using Tasks module DbContext)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection not configured");

    builder.Services.AddDbContext<TasksDbContext>(options =>
    {
        options.UseSqlServer(connectionString);
    });

    // Register DbContext as generic DbContext for OutboxRepository
    builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<TasksDbContext>());

    // Register MediatR with all module handlers
    builder.Services.AddMediatR(cfg =>
    {
        // Register all 11 module Application assemblies
        cfg.RegisterServicesFromAssemblyContaining<Auth.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Users.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Organization.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Teams.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Tasks.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Calendar.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Meetings.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Chat.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<Notifications.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<FileStorage.Application.DependencyInjection>();
        cfg.RegisterServicesFromAssemblyContaining<AuditLog.Application.DependencyInjection>();
    });

    // Register Outbox infrastructure
    builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
    builder.Services.AddScoped<OutboxProcessor>();

    // Configure Outbox options
    builder.Services.Configure<OutboxOptions>(
        builder.Configuration.GetSection(OutboxOptions.SectionName));

    // Register background service
    builder.Services.AddHostedService<OutboxBackgroundService>();

    // Build and run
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

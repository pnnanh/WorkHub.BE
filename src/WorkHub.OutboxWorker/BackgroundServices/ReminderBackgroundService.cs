using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WorkHub.OutboxWorker.Services;

namespace WorkHub.OutboxWorker.BackgroundServices;

/// <summary>
/// Background service that periodically checks for due reminders
/// - Task reminders: every 1 minute
/// - Meeting reminders: every 5 minutes
/// </summary>
public sealed class ReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderBackgroundService> _logger;
    
    private static readonly TimeSpan TaskReminderInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MeetingReminderInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(30); // How often to wake up
    private int _consecutiveFailures;

    public ReminderBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Reminder Background Service started at {Time}", DateTime.UtcNow);

        // Stagger startup to avoid all services starting at exact same time
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        var lastTaskCheck = DateTime.UtcNow;
        var lastMeetingCheck = DateTime.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.UtcNow;

                // Check task reminders every 1 minute
                if (now - lastTaskCheck >= TaskReminderInterval)
                {
                    await ProcessTaskRemindersAsync(stoppingToken);
                    lastTaskCheck = now;
                }

                // Check meeting reminders every 5 minutes
                if (now - lastMeetingCheck >= MeetingReminderInterval)
                {
                    await ProcessMeetingRemindersAsync(stoppingToken);
                    lastMeetingCheck = now;
                }

                _consecutiveFailures = 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _consecutiveFailures++;
                _logger.LogError(ex, "Error in reminder processing cycle");
            }

            // Sleep for check interval
            try
            {
                await Task.Delay(CalculateDelay(), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Reminder Background Service stopped at {Time}", DateTime.UtcNow);
    }

    private async Task ProcessTaskRemindersAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var reminderService = scope.ServiceProvider.GetRequiredService<IReminderService>();
            await reminderService.ProcessDueTaskRemindersAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process task reminders");
        }
    }

    private async Task ProcessMeetingRemindersAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var reminderService = scope.ServiceProvider.GetRequiredService<IReminderService>();
            await reminderService.ProcessDueMeetingRemindersAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process meeting reminders");
        }
    }

    private TimeSpan CalculateDelay()
    {
        if (_consecutiveFailures <= 0)
        {
            return CheckInterval;
        }

        var delayedSeconds = CheckInterval.TotalSeconds * Math.Pow(2, _consecutiveFailures - 1);
        return TimeSpan.FromSeconds(Math.Min(delayedSeconds, 300));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Reminder Background Service shutting down gracefully...");
        await base.StopAsync(cancellationToken);
    }
}

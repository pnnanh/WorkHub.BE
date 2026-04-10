using BuildingBlocks.ScheduledJobs;
using Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Tasks.Infrastructure.EF;
using WorkHub.OutboxWorker.Handlers;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace WorkHub.OutboxWorker.Services;

public sealed class ReminderService : IReminderService
{
    private readonly ILogger<ReminderService> _logger;
    private readonly IEmailService _emailService;
    private readonly TasksDbContext _tasksDbContext;
    private readonly IScheduledJobRepository _scheduledJobRepository;

    public ReminderService(
        ILogger<ReminderService> logger,
        IEmailService emailService,
        TasksDbContext tasksDbContext,
        IScheduledJobRepository scheduledJobRepository)
    {
        _logger = logger;
        _emailService = emailService;
        _tasksDbContext = tasksDbContext;
        _scheduledJobRepository = scheduledJobRepository;
    }

    public async Task ProcessDueTaskRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        _logger.LogInformation("Checking for due task reminders at {Time}", now);

        try
        {
            var dueReminders = await _tasksDbContext.Tasks
                .AsNoTracking()
                .Where(t => t.ReminderAt.HasValue
                    && t.ReminderAt.Value <= now
                    && t.Status != TaskStatusEnum.Done
                    && t.Status != TaskStatusEnum.Cancelled)
                .Select(t => new
                {
                    TaskId = t.Id.Value,
                    Title = t.Title.Value,
                    t.AssigneeId,
                    t.CreatorId,
                    t.DueDate,
                    ReminderAt = t.ReminderAt!.Value
                })
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Found {Count} due task reminders", dueReminders.Count);

            foreach (var reminder in dueReminders)
            {
                var userId = reminder.AssigneeId ?? reminder.CreatorId;

                var payload = new TaskReminderPayload(
                    reminder.TaskId,
                    userId,
                    "", // Email will be resolved by the handler or a lookup
                    reminder.Title,
                    reminder.DueDate ?? DateTime.MaxValue);

                var job = ScheduledJob.Create(
                    JobTypes.TaskReminder,
                    JsonSerializer.Serialize(payload),
                    now,
                    metadata: new ScheduledJobMetadata(
                        EntityId: reminder.TaskId,
                        EntityType: "Task"));

                await _scheduledJobRepository.AddAsync(job, cancellationToken);

                _logger.LogInformation(
                    "Scheduled reminder job for task {TaskId}, user {UserId}",
                    reminder.TaskId, userId);
            }

            // Clear processed reminders by setting ReminderAt to null
            if (dueReminders.Count > 0)
            {
                var taskIds = dueReminders.Select(r => r.TaskId).ToList();
                await _tasksDbContext.Tasks
                    .Where(t => taskIds.Contains(t.Id.Value))
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(t => t.ReminderAt, (DateTime?)null),
                        cancellationToken);
            }

            _logger.LogDebug("Task reminder processing complete");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing task reminders");
            throw;
        }
    }

    public async Task ProcessDueMeetingRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var reminderWindow = now.AddMinutes(15); // Remind 15 minutes before meeting

        _logger.LogInformation("Checking for meeting reminders between {Now} and {Window}", now, reminderWindow);

        try
        {
            // Implementation requires access to Meetings module DbContext or Read Store
            // Inject IMeetingReadStore or MeetingsDbContext when ready
            _logger.LogDebug("Meeting reminder check complete - awaiting module integration");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing meeting reminders");
            throw;
        }

        await Task.CompletedTask;
    }
}

using BuildingBlocks.ScheduledJobs;
using Infrastructure.Realtime;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Tasks.Domain.Repositories;
using TaskAggregate = Tasks.Domain.Aggregates.Task;
using TaskId = Tasks.Domain.Aggregates.TaskId;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace WorkHub.OutboxWorker.Handlers;

/// <summary>
/// Handles execution of task reminder push notification scheduled jobs.
/// 
/// This job runs from the OutboxWorker process and sends real-time push notifications
/// to task assignees via SignalR when their reminder time arrives.
/// 
/// Spec: ISSUE #2 - Complete Task Reminder System
/// Pattern: Uses built-in ScheduledJob infrastructure for idempotent, retriable execution
/// Triggers: TaskReminderSetEventHandler creates jobs of type "push.notification"
/// Benefit: Guarantees exactly-once delivery with automatic retry logic and SignalR backplane support
/// </summary>
internal sealed class TaskReminderPushNotificationHandler : IScheduledJobHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly INotificationPushService _notificationPushService;
    private readonly ILogger<TaskReminderPushNotificationHandler> _logger;

    public string JobType => JobTypes.PushNotification;

    public TaskReminderPushNotificationHandler(
        ITaskRepository taskRepository,
        INotificationPushService notificationPushService,
        ILogger<TaskReminderPushNotificationHandler> logger)
    {
        _taskRepository = taskRepository;
        _notificationPushService = notificationPushService;
        _logger = logger;
    }

    /// <summary>
    /// Executes a task reminder push notification job.
    /// 
    /// Steps:
    /// 1. Deserialize the task ID and assignee ID from job payload
    /// 2. Load the task from repository to verify it still exists
    /// 3. Validate task still needs a reminder (not cancelled/deleted/completed)
    /// 4. Build reminder notification with task details
    /// 5. Push to assignee via SignalR (if connected, else queues)
    /// 6. Job marked as completed by caller
    /// 
    /// Idempotency:
    /// - If task no longer exists or is in terminal state, job completes without error
    /// - If push fails (user offline), job is retried with exponential backoff
    /// - ScheduledJobStatus tracking prevents duplicate sends
    /// 
    /// Retry Policy:
    /// - Automatic retries with exponential backoff
    /// - Max retries configured in appsettings (typically 5)
    /// - Failed jobs moved to dead-letter queue after max retries
    /// </summary>
    public async Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Executing task reminder push notification. JobId: {JobId}, Scheduled Entity: {EntityId}",
                job.Id, job.EntityId);

            // Step 1: Deserialize payload
            var payload = JsonSerializer.Deserialize<TaskReminderPushPayload>(job.Payload ?? "{}")
                ?? throw new InvalidOperationException("Invalid task reminder push notification payload");

            _logger.LogDebug(
                "Parsed task reminder payload. TaskId: {TaskId}, AssigneeId: {AssigneeId}, Title: {Title}",
                payload.TaskId, payload.AssigneeId, payload.TaskTitle);

            // Step 2: Load and verify task
            var task = await _taskRepository.GetByIdAsync(
                TaskId.From(payload.TaskId),
                cancellationToken);

            if (task is null)
            {
                _logger.LogWarning(
                    "Task not found for reminder push notification. TaskId: {TaskId} (Task may have been deleted)",
                    payload.TaskId);
                return; // Not an error - job completes successfully
            }

            // Step 3: Validate task doesn't need to skip notification
            if (task.Status == TaskStatusEnum.Cancelled || task.Status == TaskStatusEnum.Done)
            {
                _logger.LogInformation(
                    "Task is in terminal state, skipping push notification. TaskId: {TaskId}, Status: {Status}",
                    task.Id.Value, task.Status);
                return;
            }

            // Verify assignee matches (safety check)
            if (!task.AssigneeId.HasValue || task.AssigneeId.Value != payload.AssigneeId)
            {
                _logger.LogWarning(
                    "Task assignee mismatch. Expected: {Expected}, Actual: {Actual}, TaskId: {TaskId}",
                    payload.AssigneeId, task.AssigneeId, payload.TaskId);
                return; // Task was reassigned, skip notification
            }

            // Step 4: Build and send notification
            var assigneeId = task.AssigneeId.Value;
            var notification = BuildTaskReminderNotification(task, payload, assigneeId);

            await _notificationPushService.PushToUserAsync(
                userId: assigneeId,
                notification: notification,
                ct: cancellationToken);

            _logger.LogInformation(
                "Task reminder push notification sent successfully. TaskId: {TaskId}, AssigneeId: {AssigneeId}, JobId: {JobId}",
                task.Id.Value, task.AssigneeId.Value, job.Id);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning(
                "Task reminder push notification job cancelled. JobId: {JobId}",
                job.Id);
            throw; // Let scheduler retry
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error executing task reminder push notification job. JobId: {JobId}, RetryCount: {RetryCount}",
                job.Id, job.RetryCount);
            throw; // Let scheduler retry with exponential backoff
        }
    }

    /// <summary>
    /// Builds the notification payload for task reminder push notifications.
    /// </summary>
    private static NotificationData BuildTaskReminderNotification(
        TaskAggregate task,
        TaskReminderPushPayload payload,
        Guid assigneeId)
    {
        var dueDateFormatted = task.DueDate?.ToString("yyyy-MM-dd HH:mm") ?? "soon";

        return new NotificationData
        {
            Id = Guid.NewGuid(),
            UserId = assigneeId,
            Type = "TaskReminder",
            Title = "Task Reminder",
            Message = $"Reminder: {payload.TaskTitle} is due {dueDateFormatted}",
            IsRead = false,
            CreatedAt = DateTime.UtcNow,
            Metadata = new Dictionary<string, object>
            {
                ["taskId"] = task.Id.Value,
                ["taskTitle"] = payload.TaskTitle,
                ["taskStatus"] = task.Status.ToString(),
                ["dueDate"] = task.DueDate?.ToString("o") ?? string.Empty,
                ["priority"] = task.Priority.ToString(),
            }
        };
    }
}

/// <summary>
/// Payload for task reminder push notification scheduled jobs.
/// Stored as JSON in ScheduledJob.Payload field by TaskReminderSetEventHandler.
/// </summary>
internal sealed record TaskReminderPushPayload(
    Guid TaskId,
    Guid AssigneeId,
    DateTime ReminderAt,
    string TaskTitle,
    string NotificationType = "TaskReminder");

using BuildingBlocks.Domain;
using BuildingBlocks.ScheduledJobs;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;
using System.Text.Json;
using Tasks.Domain.Events;
using Tasks.Domain.Repositories;
using TaskId = Tasks.Domain.Aggregates.TaskId;

namespace Tasks.Application.Events;

/// <summary>
/// Handles TaskReminderSetDomainEvent by scheduling BOTH email and push notification jobs.
/// 
/// This event is raised by the Task aggregate when a reminder is set.
/// We respond by creating two types of scheduled jobs for comprehensive notification:
/// 1. Email reminder (handled by TaskReminderHandler in OutboxWorker)
/// 2. Push notification (handled by real-time notification service)
/// 
/// Spec: ISSUE #2 - Complete Task Reminder System
/// Pattern: Domain Event → Multiple Scheduled Job Creation (idempotent, retriable)
/// Benefit: Decouples reminder scheduling from task domain logic, multi-channel notifications
/// </summary>
internal sealed class TaskReminderSetEventHandler : IDomainEventHandler<TaskReminderSetDomainEvent>
{
    private readonly IScheduledJobRepository _scheduledJobRepository;
    private readonly ILogger<TaskReminderSetEventHandler> _logger;
    private readonly ITaskRepository _taskRepository;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public TaskReminderSetEventHandler(
        IScheduledJobRepository scheduledJobRepository,
        ILogger<TaskReminderSetEventHandler> logger,
        ITaskRepository taskRepository,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _scheduledJobRepository = scheduledJobRepository;
        _logger = logger;
        _taskRepository = taskRepository;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    /// <summary>
    /// Handles the reminder set event by creating scheduled jobs for both email and push notifications.
    /// 
    /// Process:
    /// 1. Load task to get assignee and task details
    /// 2. Create email reminder job (JobType = task.reminder)
    /// 3. Create push notification job (JobType = push.notification)
    /// 4. Save both jobs (part of transaction with domain event saving)
    /// 5. OutboxWorker will execute both at scheduled time
    /// 
    /// Idempotency:
    /// - If called multiple times with same task ID, domain logic replaces previous reminder
    /// - Job creation is idempotent (executed as part of atomic transaction)
    /// </summary>
    public async System.Threading.Tasks.Task Handle(TaskReminderSetDomainEvent @event, CancellationToken cancellationToken = default)
    {
        try
        {
            // Step 1: Load task to get assignee and details
            var task = await _taskRepository.GetByIdAsync(TaskId.From(@event.TaskId), cancellationToken);
            if (task is null)
            {
                _logger.LogWarning("Task not found for reminder scheduling. TaskId: {TaskId}", @event.TaskId);
                return; // Task was deleted, no reminder needed
            }

            if (task.AssigneeId is null)
            {
                _logger.LogWarning("Task has no assignee for reminder scheduling. TaskId: {TaskId}", @event.TaskId);
                return; // No one to remind
            }

            var assignee = await _userIdentityIntegrationService.GetByIdAsync(task.AssigneeId.Value, cancellationToken);
            if (assignee is null || string.IsNullOrWhiteSpace(assignee.Email))
            {
                _logger.LogWarning("Task assignee email is unavailable for reminder scheduling. TaskId: {TaskId}, AssigneeId: {AssigneeId}", @event.TaskId, task.AssigneeId.Value);
                return;
            }

            _logger.LogInformation(
                "Scheduling task reminder jobs (email + push). TaskId: {TaskId}, AssigneeId: {AssigneeId}, ReminderAt: {ReminderAt}",
                @event.TaskId, task.AssigneeId.Value, @event.ReminderAt);

            // Step 2: Create EMAIL reminder job
            var emailPayload = new
            {
                taskId = @event.TaskId,
                userId = task.AssigneeId.Value,
                userEmail = assignee.Email,
                taskTitle = task.Title,
                dueDate = task.DueDate ?? @event.ReminderAt.AddDays(1)
            };

            var emailPayloadJson = JsonSerializer.Serialize(emailPayload);

            var emailJob = ScheduledJob.Create(
                jobType: JobTypes.TaskReminder,
                payload: emailPayloadJson,
                scheduledAt: @event.ReminderAt,
                metadata: new ScheduledJobMetadata
                {
                    CorrelationId = @event.EventId,
                    EntityId = @event.TaskId,
                    EntityType = "Task",
                    Priority = 10
                });

            await _scheduledJobRepository.AddAsync(emailJob, cancellationToken);

            // Step 3: Create PUSH NOTIFICATION job  
            var pushPayload = new
            {
                taskId = @event.TaskId,
                assigneeId = task.AssigneeId.Value,
                reminderAt = @event.ReminderAt,
                taskTitle = task.Title,
                notificationType = "TaskReminder"
            };

            var pushPayloadJson = JsonSerializer.Serialize(pushPayload);

            var pushNotificationJob = ScheduledJob.Create(
                jobType: JobTypes.PushNotification,
                payload: pushPayloadJson,
                scheduledAt: @event.ReminderAt,
                metadata: new ScheduledJobMetadata
                {
                    CorrelationId = @event.EventId,
                    EntityId = @event.TaskId,
                    EntityType = "Task",
                    Priority = 10
                });

            await _scheduledJobRepository.AddAsync(pushNotificationJob, cancellationToken);

            _logger.LogInformation(
                "Task reminder jobs scheduled successfully. EmailJobId: {EmailJobId}, PushJobId: {PushJobId}, TaskId: {TaskId}",
                emailJob.Id, pushNotificationJob.Id, @event.TaskId);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Task reminder scheduling cancelled for TaskId: {TaskId}", @event.TaskId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error scheduling task reminder for TaskId: {TaskId}", @event.TaskId);
            throw;
        }
    }
}

/// <summary>
/// Handles TaskReminderRemovedDomainEvent by canceling any scheduled jobs.
/// 
/// This event is raised when:
/// - A reminder is explicitly removed via RemoveReminder()
/// - A task is deleted
/// - A task is marked as completed or cancelled
/// 
/// We respond by marking any related jobs (both email and push) as cancelled to prevent duplicate notifications.
/// </summary>
internal sealed class TaskReminderRemovedEventHandler : IDomainEventHandler<TaskReminderRemovedDomainEvent>
{
    private readonly IScheduledJobRepository _scheduledJobRepository;
    private readonly ILogger<TaskReminderRemovedEventHandler> _logger;

    public TaskReminderRemovedEventHandler(
        IScheduledJobRepository scheduledJobRepository,
        ILogger<TaskReminderRemovedEventHandler> logger)
    {
        _scheduledJobRepository = scheduledJobRepository;
        _logger = logger;
    }

    /// <summary>
    /// Handles the reminder removed event by canceling all related scheduled jobs.
    /// 
    /// Process:
    /// 1. Find jobs related to this task (both email and push types)
    /// 2. Cancel any pending/scheduled jobs
    /// 3. This prevents double-execution if reminder time passes before cancellation
    /// 
    /// Idempotency:
    /// - Calling multiple times is safe (jobs already cancelled return no-op)
    /// - Integrated into Outbox transaction for consistency
    /// </summary>
    public async System.Threading.Tasks.Task Handle(TaskReminderRemovedDomainEvent @event, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Canceling task reminder jobs. TaskId: {TaskId}", @event.TaskId);
            await _scheduledJobRepository.CancelByEntityAsync("Task", @event.TaskId, cancellationToken);
            _logger.LogInformation("Task reminder jobs canceled by entity. TaskId: {TaskId}", @event.TaskId);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Task reminder cancellation cancelled for TaskId: {TaskId}", @event.TaskId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error canceling task reminder for TaskId: {TaskId}", @event.TaskId);
            throw;
        }
    }
}

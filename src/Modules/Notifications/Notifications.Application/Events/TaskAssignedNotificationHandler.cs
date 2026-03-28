using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskAssignedDomainEvent and notifies the new assignee
/// PLAN B - Phase 1: Idempotent notification handler pattern
/// </summary>
public class TaskAssignedNotificationHandler : INotificationHandler<TaskAssignedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<TaskAssignedNotificationHandler> _logger;

    public TaskAssignedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskAssignedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(TaskAssignedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(TaskAssignedNotificationHandler);

        try
        {
            // ? STEP 1: Idempotency check
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation(
                    "Duplicate TaskAssigned event {MessageId}, skipping notification",
                    messageId);
                return;
            }

            // ? STEP 2: Create notification for assignee
            var notificationResult = Notification.Create(
                userId: notification.AssigneeId,
                type: NotificationType.Info,
                title: "Task Assigned to You",
                message: $"You have been assigned a task by user {notification.AssignedById}",
                utcNow: DateTimeOffset.UtcNow.UtcDateTime,
                data: null,
                relatedEntityType: "Task",
                relatedEntityId: notification.TaskId,
                expiresAt: DateTime.UtcNow.AddDays(30));

            if (notificationResult.IsFailure)
            {
                _logger.LogWarning(
                    "Failed to create notification for TaskAssigned event {MessageId}: {Error}",
                    messageId, notificationResult.Error);
                return;
            }

            // ? STEP 3: Save notification
            await _repository.AddAsync(notificationResult.Value, cancellationToken);

            _logger.LogInformation(
                "Created notification for assignee {AssigneeId} for task {TaskId}",
                notification.AssigneeId, notification.TaskId);

            // ? STEP 4: Mark as processed
            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"NotificationId: {notificationResult.Value.Id.Value}",
                cancellationToken);

            _logger.LogInformation(
                "Processed TaskAssigned event for task {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for TaskAssigned event {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

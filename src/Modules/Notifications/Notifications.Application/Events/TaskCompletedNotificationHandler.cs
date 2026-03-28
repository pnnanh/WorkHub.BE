using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskCompletedDomainEvent and notifies task creator
/// PLAN B - Phase 1: Example of idempotent notification handler
/// </summary>
public class TaskCompletedNotificationHandler : INotificationHandler<TaskCompletedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<TaskCompletedNotificationHandler> _logger;

    public TaskCompletedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskCompletedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(TaskCompletedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(TaskCompletedNotificationHandler);

        try
        {
            // ? STEP 1: Idempotency check
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation(
                    "Duplicate TaskCompleted event {MessageId}, skipping notification",
                    messageId);
                return;
            }

            // ? STEP 2: Create notification for task creator
            // Note: In production, you'd fetch the task to get CreatedBy user and assignee
            // For now, we'll notify the person who completed it as confirmation
            var notificationResult = Notification.Create(
                userId: notification.CompletedById,
                type: NotificationType.Success,
                title: "Task Completed",
                message: $"Task has been marked as completed on {notification.CompletedAt:g}",
                utcNow: DateTimeOffset.UtcNow.UtcDateTime,
                data: null,
                relatedEntityType: "Task",
                relatedEntityId: notification.TaskId,
                expiresAt: DateTime.UtcNow.AddDays(30));

            if (notificationResult.IsFailure)
            {
                _logger.LogWarning(
                    "Failed to create notification for TaskCompleted event {MessageId}: {Error}",
                    messageId, notificationResult.Error);
                return;
            }

            // ? STEP 3: Save
            await _repository.AddAsync(notificationResult.Value, cancellationToken);

            // ? STEP 4: Mark as processed
            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"NotificationId: {notificationResult.Value.Id.Value}",
                cancellationToken);

            _logger.LogInformation(
                "Created completion notification for task {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for TaskCompleted event {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

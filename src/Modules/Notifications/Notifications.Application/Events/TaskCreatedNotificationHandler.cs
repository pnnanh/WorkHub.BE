using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskCreatedDomainEvent and creates in-app notification for the assignee
/// PLAN B - Phase 1: Notifications module as consumer with idempotency
/// </summary>
public class TaskCreatedNotificationHandler : INotificationHandler<TaskCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<TaskCreatedNotificationHandler> _logger;

    public TaskCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskCreatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(TaskCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        // Extract MessageId from domain event
        var messageId = notification.EventId;
        var handlerType = nameof(TaskCreatedNotificationHandler);

        try
        {
            // ? STEP 1: Idempotency check (CRITICAL!)
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation(
                    "Duplicate TaskCreated event {MessageId}, skipping notification",
                    messageId);
                return;
            }

            // ? STEP 2: Create in-app notification
            // Note: TaskCreatedDomainEvent doesn't have AssigneeId
            // In production, you'd query the Task aggregate to get assignee
            // For now, we'll notify the creator that task was created
            var notificationResult = Notification.Create(
                userId: notification.CreatorId,
                type: NotificationType.Success,
                title: "Task Created",
                message: $"Your task '{notification.Title}' has been created successfully",
                utcNow: DateTimeOffset.UtcNow.UtcDateTime,
                data: null,
                relatedEntityType: "Task",
                relatedEntityId: notification.TaskId,
                expiresAt: DateTime.UtcNow.AddDays(30));

            if (notificationResult.IsFailure)
            {
                _logger.LogWarning(
                    "Failed to create notification for TaskCreated event {MessageId}: {Error}",
                    messageId, notificationResult.Error);
                return;
            }

            // ? STEP 3: Save notification
            await _repository.AddAsync(notificationResult.Value, cancellationToken);

            // ? STEP 4: Mark as processed (prevents duplicates)
            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"NotificationId: {notificationResult.Value.Id.Value}",
                cancellationToken);

            _logger.LogInformation(
                "Created in-app notification for task {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);
        }
        catch (Exception ex)
        {
            // ? STEP 5: Log error but don't throw (OutboxProcessor will retry)
            _logger.LogError(ex,
                "Failed to create notification for TaskCreated event {TaskId}, MessageId {MessageId}",
                notification.TaskId, messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

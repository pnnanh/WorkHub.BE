using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskAssignedDomainEvent and notifies the new assignee
/// PLAN B - Phase 1: Idempotent notification handler pattern
/// </summary>
public class TaskAssignedNotificationHandler : IdempotentDomainEventHandler<TaskAssignedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public TaskAssignedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskAssignedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(TaskAssignedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.AssigneeId,
            type: NotificationType.TaskAssigned,
            title: "Task Assigned to You",
            message: $"You have been assigned a task by user {notification.AssignedById}",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "Task",
            relatedEntityId: notification.TaskId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsFailure)
        {
            Logger.LogWarning(
                "Failed to create notification for TaskAssigned event {TaskId}: {Error}",
                notification.TaskId,
                notificationResult.Error);
            return $"TaskId: {notification.TaskId}, NotificationSkipped: true";
        }

        await _repository.AddAsync(notificationResult.Value, cancellationToken);

        Logger.LogInformation(
            "Processed TaskAssigned event for task {TaskId}",
            notification.TaskId);

        return $"NotificationId: {notificationResult.Value.Id.Value}";
    }
}

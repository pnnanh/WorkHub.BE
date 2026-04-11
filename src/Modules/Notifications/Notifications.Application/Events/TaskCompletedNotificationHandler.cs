using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskCompletedDomainEvent and notifies task creator
/// PLAN B - Phase 1: Example of idempotent notification handler
/// </summary>
public class TaskCompletedNotificationHandler : IdempotentDomainEventHandler<TaskCompletedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public TaskCompletedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskCompletedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(TaskCompletedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.CompletedById,
            type: NotificationType.TaskStatusChanged,
            title: "Task Completed",
            message: $"Task has been marked as completed on {notification.CompletedAt:g}",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "Task",
            relatedEntityId: notification.TaskId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsFailure)
        {
            Logger.LogWarning(
                "Failed to create notification for TaskCompleted event {TaskId}: {Error}",
                notification.TaskId,
                notificationResult.Error);
            return $"TaskId: {notification.TaskId}, NotificationSkipped: true";
        }

        await _repository.AddAsync(notificationResult.Value, cancellationToken);

        Logger.LogInformation(
            "Created completion notification for task {TaskId}",
            notification.TaskId);

        return $"NotificationId: {notificationResult.Value.Id.Value}";
    }
}

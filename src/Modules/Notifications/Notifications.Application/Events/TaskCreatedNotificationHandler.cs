using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TaskCreatedDomainEvent and creates in-app notification for the assignee
/// PLAN B - Phase 1: Notifications module as consumer with idempotency
/// </summary>
public class TaskCreatedNotificationHandler : IdempotentDomainEventHandler<TaskCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public TaskCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TaskCreatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(TaskCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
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
            Logger.LogWarning(
                "Failed to create notification for TaskCreated event {TaskId}: {Error}",
                notification.TaskId,
                notificationResult.Error);
            return $"TaskId: {notification.TaskId}, NotificationSkipped: true";
        }

        await _repository.AddAsync(notificationResult.Value, cancellationToken);

        Logger.LogInformation(
            "Created in-app notification for task {TaskId}",
            notification.TaskId);

        return $"NotificationId: {notificationResult.Value.Id.Value}";
    }
}

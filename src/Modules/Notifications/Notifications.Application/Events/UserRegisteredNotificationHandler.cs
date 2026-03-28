using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles UserRegisteredDomainEvent and sends welcome notification
/// </summary>
public class UserRegisteredNotificationHandler : IdempotentDomainEventHandler<UserRegisteredIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public UserRegisteredNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<UserRegisteredNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(UserRegisteredIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.UserId,
            type: NotificationType.Success,
            title: "Welcome to WorkHub!",
            message: $"Welcome {notification.Email}! Your account has been created successfully. Start by creating your first task or joining a team.",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "User",
            relatedEntityId: notification.UserId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation("Created welcome notification for new user {UserId}", notification.UserId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped welcome notification for user {UserId}", notification.UserId);
        return $"UserId: {notification.UserId}, NotificationSkipped: true";
    }
}

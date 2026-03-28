using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles UserProfileUpdatedDomainEvent and notifies the user
/// </summary>
public class UserProfileUpdatedNotificationHandler : IdempotentDomainEventHandler<UserProfileUpdatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public UserProfileUpdatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<UserProfileUpdatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(UserProfileUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.UserId,
            type: NotificationType.Success,
            title: "Profile Updated",
            message: "Your profile has been updated successfully",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "User",
            relatedEntityId: notification.UserId,
            expiresAt: DateTime.UtcNow.AddDays(7));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation(
                "Created notification for user profile update {UserId}",
                notification.UserId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped profile update notification for user {UserId}", notification.UserId);
        return $"UserId: {notification.UserId}, NotificationSkipped: true";
    }
}

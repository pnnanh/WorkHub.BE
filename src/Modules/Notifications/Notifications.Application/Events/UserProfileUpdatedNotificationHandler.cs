using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles UserProfileUpdatedDomainEvent and notifies the user
/// </summary>
public class UserProfileUpdatedNotificationHandler : INotificationHandler<UserProfileUpdatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<UserProfileUpdatedNotificationHandler> _logger;

    public UserProfileUpdatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<UserProfileUpdatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(UserProfileUpdatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(UserProfileUpdatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate UserProfileUpdated event {MessageId}, skipping", messageId);
                return;
            }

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
            }

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"NotificationId: {notificationResult.Value?.Id.Value}",
                cancellationToken);

            _logger.LogInformation(
                "Created notification for user profile update {UserId}",
                notification.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for UserProfileUpdated event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

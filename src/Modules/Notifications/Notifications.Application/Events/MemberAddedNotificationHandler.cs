using BuildingBlocks.Idempotency;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using Organization.Domain.Events;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MemberAddedDomainEvent and notifies the new member
/// </summary>
public class MemberAddedNotificationHandler : INotificationHandler<MemberAddedDomainEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<MemberAddedNotificationHandler> _logger;

    public MemberAddedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MemberAddedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(MemberAddedDomainEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(MemberAddedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate MemberAdded event {MessageId}, skipping", messageId);
                return;
            }

            // Notify the new member
            var notificationResult = Notification.Create(
                userId: notification.MemberId,
                type: NotificationType.Success,
                title: "Added to Organization",
                message: $"You've been added to an organization with role: {notification.Role}",
                data: null,
                relatedEntityType: "Organization",
                relatedEntityId: notification.OrganizationId,
                expiresAt: DateTime.UtcNow.AddDays(30));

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
                "Created notification for new member {MemberId} in organization {OrganizationId}",
                notification.MemberId, notification.OrganizationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for MemberAdded event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

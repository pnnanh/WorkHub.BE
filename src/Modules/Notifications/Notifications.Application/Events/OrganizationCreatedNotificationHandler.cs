using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles OrganizationCreatedDomainEvent and notifies the creator
/// </summary>
public class OrganizationCreatedNotificationHandler : INotificationHandler<OrganizationCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<OrganizationCreatedNotificationHandler> _logger;

    public OrganizationCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<OrganizationCreatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(OrganizationCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(OrganizationCreatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate OrganizationCreated event {MessageId}, skipping", messageId);
                return;
            }

            var notificationResult = Notification.Create(
                userId: notification.CreatorId,
                type: NotificationType.Success,
                title: "Organization Created",
                message: $"Your organization '{notification.Name}' has been created successfully",
                utcNow: DateTimeOffset.UtcNow.UtcDateTime,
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
                "Created notification for organization creation {OrganizationId}",
                notification.OrganizationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for OrganizationCreated event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

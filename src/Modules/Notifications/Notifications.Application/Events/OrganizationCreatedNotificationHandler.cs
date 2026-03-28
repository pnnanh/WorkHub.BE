using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles OrganizationCreatedDomainEvent and notifies the creator
/// </summary>
public class OrganizationCreatedNotificationHandler : IdempotentDomainEventHandler<OrganizationCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public OrganizationCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<OrganizationCreatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(OrganizationCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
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
            Logger.LogInformation(
                "Created notification for organization creation {OrganizationId}",
                notification.OrganizationId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped organization creation notification for organization {OrganizationId}", notification.OrganizationId);
        return $"OrganizationId: {notification.OrganizationId}, NotificationSkipped: true";
    }
}

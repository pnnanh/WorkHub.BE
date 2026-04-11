using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MemberAddedDomainEvent and notifies the new member
/// </summary>
public class MemberAddedNotificationHandler : IdempotentDomainEventHandler<MemberAddedToOrganizationIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public MemberAddedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MemberAddedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(MemberAddedToOrganizationIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.UserId,
            type: NotificationType.OrganizationInvitation,
            title: "Added to Organization",
            message: $"You've been added to an organization with role: {notification.Role}",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "Organization",
            relatedEntityId: notification.OrganizationId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation(
                "Created notification for new member {UserId} in organization {OrganizationId}",
                notification.UserId,
                notification.OrganizationId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped member added notification for organization {OrganizationId}", notification.OrganizationId);
        return $"OrganizationId: {notification.OrganizationId}, NotificationSkipped: true";
    }
}

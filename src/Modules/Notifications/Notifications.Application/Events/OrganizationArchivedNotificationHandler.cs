using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Application.Events;

public sealed class OrganizationArchivedNotificationHandler : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public OrganizationArchivedNotificationHandler(
        INotificationRepository notificationRepository,
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        INotificationsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _notificationRepository = notificationRepository;
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        OrganizationArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var memberIds = await _organizationMembershipIntegrationService
            .GetMemberUserIdsAsync(notification.OrganizationId, cancellationToken);

        var createdCount = 0;
        foreach (var memberId in memberIds)
        {
            var notificationResult = NotificationAggregate.Create(
                userId: memberId,
                type: NotificationType.System,
                title: "Organization Archived",
                message: $"An organization you belong to has been archived. Related teams and tasks may be affected.",
                utcNow: DateTime.UtcNow,
                relatedEntityType: "Organization",
                relatedEntityId: notification.OrganizationId,
                expiresAt: DateTime.UtcNow.AddDays(30));

            if (notificationResult.IsSuccess)
            {
                await _notificationRepository.AddAsync(notificationResult.Value, cancellationToken);
                createdCount++;
            }
        }

        if (createdCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Created {NotificationCount} notifications for archived organization {OrganizationId}",
            createdCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, NotificationsCreated: {createdCount}";
    }
}

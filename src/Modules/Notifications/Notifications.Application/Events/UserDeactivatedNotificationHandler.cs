using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace Notifications.Application.Events;

public sealed class UserDeactivatedNotificationHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IOrganizationMembershipIntegrationService _organizationMembershipIntegrationService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public UserDeactivatedNotificationHandler(
        INotificationRepository notificationRepository,
        IOrganizationMembershipIntegrationService organizationMembershipIntegrationService,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _notificationRepository = notificationRepository;
        _organizationMembershipIntegrationService = organizationMembershipIntegrationService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    protected override async Task<string> HandleCoreAsync(UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var organizationIds = await _organizationMembershipIntegrationService.GetOrganizationIdsForUserAsync(notification.UserId, cancellationToken);
        var adminIds = new HashSet<Guid>();

        foreach (var organizationId in organizationIds)
        {
            var orgAdminIds = await _organizationMembershipIntegrationService.GetAdminAndOwnerUserIdsAsync(organizationId, cancellationToken);
            foreach (var adminId in orgAdminIds)
            {
                if (adminId != notification.UserId)
                {
                    adminIds.Add(adminId);
                }
            }
        }

        var createdCount = 0;
        foreach (var adminId in adminIds)
        {
            var adminUser = await _userIdentityIntegrationService.GetByIdAsync(adminId, cancellationToken);
            if (adminUser is null || adminUser.Status != UserStatus.Active)
            {
                continue;
            }

            var notificationResult = Notification.Create(
                userId: adminId,
                type: NotificationType.System,
                title: "User Deactivated",
                message: $"User {notification.UserId} was deactivated. Reason: {notification.Reason}",
                utcNow: DateTime.UtcNow,
                data: null,
                relatedEntityType: "User",
                relatedEntityId: notification.UserId,
                expiresAt: DateTime.UtcNow.AddDays(30));

            if (notificationResult.IsSuccess)
            {
                await _notificationRepository.AddAsync(notificationResult.Value, cancellationToken);
                createdCount++;
            }
        }

        Logger.LogInformation(
            "Created {NotificationCount} deactivation notifications for user {UserId}",
            createdCount,
            notification.UserId);

        return $"UserId: {notification.UserId}, NotificationsCreated: {createdCount}";
    }
}
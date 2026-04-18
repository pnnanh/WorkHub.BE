using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Application.Events;

public sealed class TeamArchivedNotificationHandler : IdempotentDomainEventHandler<TeamArchivedIntegrationEvent>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ITeamMembershipIntegrationService _teamMembershipIntegrationService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public TeamArchivedNotificationHandler(
        INotificationRepository notificationRepository,
        ITeamMembershipIntegrationService teamMembershipIntegrationService,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        INotificationsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<TeamArchivedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _notificationRepository = notificationRepository;
        _teamMembershipIntegrationService = teamMembershipIntegrationService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        TeamArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var memberIds = await _teamMembershipIntegrationService.GetTeamMemberUserIdsAsync(
            notification.TeamId,
            cancellationToken);

        var createdCount = 0;
        foreach (var memberId in memberIds)
        {
            var member = await _userIdentityIntegrationService.GetByIdAsync(memberId, cancellationToken);
            if (member is null || member.Status != UserStatus.Active)
            {
                continue;
            }

            var notificationResult = NotificationAggregate.Create(
                userId: memberId,
                type: NotificationType.System,
                title: "Team Archived",
                message: "A team you belong to has been archived.",
                utcNow: DateTime.UtcNow,
                relatedEntityType: "Team",
                relatedEntityId: notification.TeamId,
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
            "Created {NotificationCount} notifications for archived team {TeamId}",
            createdCount,
            notification.TeamId);

        return $"TeamId: {notification.TeamId}, NotificationsCreated: {createdCount}";
    }
}

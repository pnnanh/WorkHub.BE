using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TeamMemberAddedDomainEvent and notifies the new team member
/// </summary>
public class TeamMemberAddedNotificationHandler : IdempotentDomainEventHandler<TeamMemberAddedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public TeamMemberAddedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberAddedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(TeamMemberAddedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.UserId,
            type: NotificationType.TeamInvitation,
            title: "Added to Team",
            message: "You've been added to a team",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "Team",
            relatedEntityId: notification.TeamId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation(
                "Created notification for new team member {UserId} in team {TeamId}",
                notification.UserId,
                notification.TeamId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped team member added notification for team {TeamId}", notification.TeamId);
        return $"TeamId: {notification.TeamId}, NotificationSkipped: true";
    }
}

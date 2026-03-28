using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TeamCreatedDomainEvent and notifies the creator
/// </summary>
public class TeamCreatedNotificationHandler : IdempotentDomainEventHandler<TeamCreatedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public TeamCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TeamCreatedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(TeamCreatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var notificationResult = Notification.Create(
            userId: notification.LeadId,
            type: NotificationType.Success,
            title: "Team Created",
            message: $"Your team '{notification.Name}' has been created successfully",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "Team",
            relatedEntityId: notification.TeamId,
            expiresAt: DateTime.UtcNow.AddDays(30));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation("Created notification for team creation {TeamId}", notification.TeamId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped team creation notification for team {TeamId}", notification.TeamId);
        return $"TeamId: {notification.TeamId}, NotificationSkipped: true";
    }
}

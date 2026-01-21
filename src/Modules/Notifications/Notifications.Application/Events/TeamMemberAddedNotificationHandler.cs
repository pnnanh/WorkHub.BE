using BuildingBlocks.Idempotency;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;
using Teams.Domain.Events;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TeamMemberAddedDomainEvent and notifies the new team member
/// </summary>
public class TeamMemberAddedNotificationHandler : INotificationHandler<TeamMemberAddedDomainEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<TeamMemberAddedNotificationHandler> _logger;

    public TeamMemberAddedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberAddedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(TeamMemberAddedDomainEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(TeamMemberAddedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate TeamMemberAdded event {MessageId}, skipping", messageId);
                return;
            }

            var notificationResult = Notification.Create(
                userId: notification.MemberId,
                type: NotificationType.Info,
                title: "Added to Team",
                message: $"You've been added to a team with role: {notification.Role}",
                data: null,
                relatedEntityType: "Team",
                relatedEntityId: notification.TeamId,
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
                "Created notification for new team member {MemberId} in team {TeamId}",
                notification.MemberId, notification.TeamId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for TeamMemberAdded event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

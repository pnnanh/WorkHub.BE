using BuildingBlocks.Idempotency;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;
using Teams.Domain.Events;

namespace Notifications.Application.Events;

/// <summary>
/// Handles TeamCreatedDomainEvent and notifies the creator
/// </summary>
public class TeamCreatedNotificationHandler : INotificationHandler<TeamCreatedDomainEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<TeamCreatedNotificationHandler> _logger;

    public TeamCreatedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<TeamCreatedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(TeamCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(TeamCreatedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate TeamCreated event {MessageId}, skipping", messageId);
                return;
            }

            var notificationResult = Notification.Create(
                userId: notification.CreatedBy,
                type: NotificationType.Success,
                title: "Team Created",
                message: $"Your team '{notification.Name}' has been created successfully",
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
                "Created notification for team creation {TeamId}",
                notification.TeamId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to create notification for TeamCreated event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

using BuildingBlocks.Messaging;
using Infrastructure.Messaging.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumer for processing notification events from RabbitMQ
/// </summary>
public sealed class SendNotificationConsumer : IMessageConsumer<SendNotificationEvent>
{
    private readonly IPublisher _publisher;
    private readonly ILogger<SendNotificationConsumer> _logger;

    public SendNotificationConsumer(
        IPublisher publisher,
        ILogger<SendNotificationConsumer> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task HandleAsync(SendNotificationEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing notification for user {UserId}: {Title}",
            message.UserId, message.Title);

        try
        {
            // Create and send notification command via MediatR
            // This integrates with the existing Notifications module
            var command = new CreateNotificationFromQueueCommand(
                UserId: message.UserId,
                Title: message.Title,
                Message: message.Message,
                Type: message.Type,
                RelatedEntityId: message.RelatedEntityId,
                RelatedEntityType: message.RelatedEntityType,
                ActionUrl: message.ActionUrl);

            await _publisher.Publish(command, cancellationToken);

            _logger.LogDebug(
                "Successfully processed notification {EventId} for user {UserId}",
                message.EventId, message.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to process notification {EventId} for user {UserId}",
                message.EventId, message.UserId);
            throw new InvalidOperationException(
                $"Failed to process notification '{message.EventId}' for user '{message.UserId}'.",
                ex);
        }
    }
}

/// <summary>
/// Consumer for processing batch notification events
/// </summary>
public sealed class SendBatchNotificationConsumer : IMessageConsumer<SendBatchNotificationEvent>
{
    private readonly IPublisher _publisher;
    private readonly ILogger<SendBatchNotificationConsumer> _logger;

    public SendBatchNotificationConsumer(
        IPublisher publisher,
        ILogger<SendBatchNotificationConsumer> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task HandleAsync(SendBatchNotificationEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing batch notification for {UserCount} users: {Title}",
            message.UserIds.Count, message.Title);

        var successCount = 0;
        var failureCount = 0;

        foreach (var userId in message.UserIds)
        {
            try
            {
                var command = new CreateNotificationFromQueueCommand(
                    UserId: userId,
                    Title: message.Title,
                    Message: message.Message,
                    Type: message.Type,
                    RelatedEntityId: message.RelatedEntityId,
                    RelatedEntityType: message.RelatedEntityType,
                    ActionUrl: null);

                await _publisher.Publish(command, cancellationToken);
                successCount++;
            }
            catch (Exception ex)
            {
                failureCount++;
                _logger.LogWarning(
                    ex,
                    "Failed to send notification to user {UserId} in batch {EventId}",
                    userId, message.EventId);
            }
        }

        _logger.LogInformation(
            "Batch notification {EventId} completed: {SuccessCount} sent, {FailureCount} failed",
            message.EventId, successCount, failureCount);

        if (failureCount > 0 && successCount == 0)
        {
            throw new InvalidOperationException(
                $"All notifications in batch {message.EventId} failed");
        }
    }
}

/// <summary>
/// Internal command for creating notifications from queue
/// This is published via MediatR to the Notifications module handler
/// </summary>
public sealed record CreateNotificationFromQueueCommand(
    Guid UserId,
    string Title,
    string Message,
    SharedKernel.Domain.Enums.NotificationType Type,
    Guid? RelatedEntityId,
    string? RelatedEntityType,
    string? ActionUrl) : INotification;

using BuildingBlocks.Messaging;
using BuildingBlocks.Cqrs;
using Infrastructure.Messaging.Events;
using Microsoft.Extensions.Logging;
using Notifications.Application.Commands.SendNotification;

namespace Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumer for processing notification events from RabbitMQ
/// </summary>
public sealed class SendNotificationConsumer : IMessageConsumer<SendNotificationEvent>
{
    private readonly IRequestSender _sender;
    private readonly ILogger<SendNotificationConsumer> _logger;

    public SendNotificationConsumer(
        IRequestSender sender,
        ILogger<SendNotificationConsumer> logger)
    {
        _sender = sender;
        _logger = logger;
    }

    public async Task HandleAsync(SendNotificationEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing notification for user {UserId}: {Title}",
            message.UserId, message.Title);

        try
        {
            // Forward queue message to Notifications module command pipeline.
            var command = new SendNotificationCommand(
                UserId: message.UserId,
                Type: message.Type,
                Title: message.Title,
                Message: message.Message,
                Data: message.ActionUrl,
                RelatedEntityType: message.RelatedEntityType,
                RelatedEntityId: message.RelatedEntityId);

            await _sender.Send(command, cancellationToken);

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
    private readonly IRequestSender _sender;
    private readonly ILogger<SendBatchNotificationConsumer> _logger;

    public SendBatchNotificationConsumer(
        IRequestSender sender,
        ILogger<SendBatchNotificationConsumer> logger)
    {
        _sender = sender;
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
                var command = new SendNotificationCommand(
                    UserId: userId,
                    Type: message.Type,
                    Title: message.Title,
                    Message: message.Message,
                    Data: null,
                    RelatedEntityType: message.RelatedEntityType,
                    RelatedEntityId: message.RelatedEntityId);

                await _sender.Send(command, cancellationToken);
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

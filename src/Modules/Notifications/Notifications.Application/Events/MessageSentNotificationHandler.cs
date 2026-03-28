using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MessageSentDomainEvent and notifies chat room members
/// Note: In production, you'd query the chat room to get members
/// </summary>
public class MessageSentNotificationHandler : INotificationHandler<MessageSentIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<MessageSentNotificationHandler> _logger;

    public MessageSentNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<MessageSentNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(MessageSentIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(MessageSentNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate MessageSent event {MessageId}, skipping", messageId);
                return;
            }

            // Note: In production, you would:
            // 1. Query the ChatRoom to get all members
            // 2. Exclude the sender
            // 3. Create notifications for each member
            // For now, we just mark as processed to demonstrate the pattern

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"MessageId: {notification.MessageId}, ChatRoomId: {notification.ChatRoomId}",
                cancellationToken);

            _logger.LogInformation(
                "Processed MessageSent event for chat room {ChatRoomId}",
                notification.ChatRoomId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process MessageSent event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

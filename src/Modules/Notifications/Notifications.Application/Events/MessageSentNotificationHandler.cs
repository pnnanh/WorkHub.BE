using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;

namespace Notifications.Application.Events;

/// <summary>
/// Handles MessageSentDomainEvent and notifies chat room members
/// Note: In production, you'd query the chat room to get members
/// </summary>
public class MessageSentNotificationHandler : IdempotentDomainEventHandler<MessageSentIntegrationEvent>
{
    public MessageSentNotificationHandler(
        IIdempotencyStore idempotency,
        ILogger<MessageSentNotificationHandler> logger)
        : base(idempotency, logger)
    {
    }

    protected override Task<string> HandleCoreAsync(MessageSentIntegrationEvent notification, CancellationToken cancellationToken)
    {
        Logger.LogInformation("Processed MessageSent event for chat room {ChatRoomId}", notification.ChatRoomId);
        return Task.FromResult($"MessageId: {notification.MessageId}, ChatRoomId: {notification.ChatRoomId}");
    }
}

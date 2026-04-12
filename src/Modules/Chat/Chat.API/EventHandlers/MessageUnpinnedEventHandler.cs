using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessageUnpinnedEventHandler : IdempotentDomainEventHandler<MessageUnpinnedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageUnpinnedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<MessageUnpinnedEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(MessageUnpinnedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "MessageUnpinned",
            new
            {
                messageId = notification.MessageId.ToString(),
                chatRoomId = notification.ChatRoomId.ToString(),
                unpinnedAt = DateTime.UtcNow
            },
            cancellationToken);

            return $"ChatRoomId: {notification.ChatRoomId}, MessageId: {notification.MessageId}";
    }
}

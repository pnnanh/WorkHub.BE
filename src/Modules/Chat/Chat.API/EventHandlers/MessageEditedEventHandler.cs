using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessageEditedEventHandler : IdempotentDomainEventHandler<MessageEditedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageEditedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<MessageEditedEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(MessageEditedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "MessageEdited",
            new
            {
                messageId = notification.MessageId.ToString(),
                chatRoomId = notification.ChatRoomId.ToString(),
                newContent = notification.NewContent,
                editedAt = DateTime.UtcNow
            },
            cancellationToken);

            return $"ChatRoomId: {notification.ChatRoomId}, MessageId: {notification.MessageId}";
    }
}

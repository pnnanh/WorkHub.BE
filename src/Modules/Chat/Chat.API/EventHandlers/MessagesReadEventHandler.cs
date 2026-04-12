using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessagesReadEventHandler : IdempotentDomainEventHandler<MessagesReadDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessagesReadEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<MessagesReadEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(MessagesReadDomainEvent notification, CancellationToken cancellationToken)
    {
        var roomId = notification.ChatRoomId.ToString();
        var userId = notification.UserId.ToString();
        var lastReadMessageId = notification.LastReadMessageId.ToString();

        await _hubContext.Clients.Group(roomId).SendAsync(
            "MessagesRead",
            new
            {
                roomId,
                userId,
                lastReadMessageId,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);

            return $"ChatRoomId: {notification.ChatRoomId}, UserId: {notification.UserId}, LastReadMessageId: {notification.LastReadMessageId}";
    }
}

using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessagesReadEventHandler : IDomainEventHandler<MessagesReadDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessagesReadEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MessagesReadDomainEvent notification, CancellationToken cancellationToken)
    {
        // Broadcast to all clients in the room that messages were read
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
    }
}

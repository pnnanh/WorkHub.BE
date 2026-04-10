using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessagePinnedEventHandler : IDomainEventHandler<MessagePinnedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessagePinnedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MessagePinnedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "MessagePinned",
            new
            {
                messageId = notification.MessageId.ToString(),
                chatRoomId = notification.ChatRoomId.ToString(),
                pinnedById = notification.PinnedById.ToString(),
                pinnedAt = DateTime.UtcNow
            },
            cancellationToken);
    }
}

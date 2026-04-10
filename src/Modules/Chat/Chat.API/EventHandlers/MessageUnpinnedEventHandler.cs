using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessageUnpinnedEventHandler : IDomainEventHandler<MessageUnpinnedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageUnpinnedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MessageUnpinnedDomainEvent notification, CancellationToken cancellationToken)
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
    }
}

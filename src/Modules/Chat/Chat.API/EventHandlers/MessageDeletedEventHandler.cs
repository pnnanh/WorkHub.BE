using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessageDeletedEventHandler : IDomainEventHandler<MessageDeletedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageDeletedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MessageDeletedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "MessageDeleted",
            new
            {
                messageId = notification.MessageId.ToString(),
                chatRoomId = notification.ChatRoomId.ToString(),
                deletedAt = DateTime.UtcNow
            },
            cancellationToken);
    }
}

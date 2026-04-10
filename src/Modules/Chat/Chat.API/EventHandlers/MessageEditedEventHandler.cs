using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MessageEditedEventHandler : IDomainEventHandler<MessageEditedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MessageEditedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MessageEditedDomainEvent notification, CancellationToken cancellationToken)
    {
        // We need to get the ChatRoomId from the message to broadcast to the correct group.
        // The MessageEditedDomainEvent includes MessageId and ChatRoomId.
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
    }
}

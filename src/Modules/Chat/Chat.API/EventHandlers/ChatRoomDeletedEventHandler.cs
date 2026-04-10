using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class ChatRoomDeletedEventHandler : IDomainEventHandler<ChatRoomDeletedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatRoomDeletedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(ChatRoomDeletedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "RoomDeleted",
            new
            {
                chatRoomId = notification.ChatRoomId.ToString(),
                deletedById = notification.DeletedById.ToString()
            },
            cancellationToken);
    }
}

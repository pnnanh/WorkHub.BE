using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class RoomMemberAddedEventHandler : IDomainEventHandler<RoomMemberAddedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public RoomMemberAddedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(RoomMemberAddedDomainEvent notification, CancellationToken cancellationToken)
    {
        // Broadcast to all clients in the room that a member was added
        var roomId = notification.ChatRoomId.ToString();
        var userId = notification.UserId.ToString();

        await _hubContext.Clients.Group(roomId).SendAsync(
            "MemberAdded",
            new
            {
                roomId,
                userId,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);
    }
}

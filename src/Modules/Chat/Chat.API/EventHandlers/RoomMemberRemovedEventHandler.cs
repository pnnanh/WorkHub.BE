using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class RoomMemberRemovedEventHandler : IDomainEventHandler<RoomMemberRemovedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public RoomMemberRemovedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(RoomMemberRemovedDomainEvent notification, CancellationToken cancellationToken)
    {
        // Broadcast to all clients in the room that a member was removed
        var roomId = notification.ChatRoomId.ToString();
        var userId = notification.UserId.ToString();

        await _hubContext.Clients.Group(roomId).SendAsync(
            "MemberRemoved",
            new
            {
                roomId,
                userId,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);
    }
}

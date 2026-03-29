using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class MemberLeftRoomEventHandler : IDomainEventHandler<MemberLeftRoomDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public MemberLeftRoomEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(MemberLeftRoomDomainEvent notification, CancellationToken cancellationToken)
    {
        // Broadcast to all clients in the room that a member left
        var roomId = notification.ChatRoomId.ToString();
        var userId = notification.UserId.ToString();

        await _hubContext.Clients.Group(roomId).SendAsync(
            "MemberLeft",
            new
            {
                roomId,
                userId,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);
    }
}

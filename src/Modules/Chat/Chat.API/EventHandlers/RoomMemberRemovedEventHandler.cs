using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class RoomMemberRemovedEventHandler : IdempotentDomainEventHandler<RoomMemberRemovedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public RoomMemberRemovedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<RoomMemberRemovedEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(RoomMemberRemovedDomainEvent notification, CancellationToken cancellationToken)
    {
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

            return $"ChatRoomId: {notification.ChatRoomId}, UserId: {notification.UserId}";
    }
}

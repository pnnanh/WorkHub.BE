using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class ChatRoomDeletedEventHandler : IdempotentDomainEventHandler<ChatRoomDeletedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatRoomDeletedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<ChatRoomDeletedEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(ChatRoomDeletedDomainEvent notification, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(notification.ChatRoomId.ToString()).SendAsync(
            "RoomDeleted",
            new
            {
                chatRoomId = notification.ChatRoomId.ToString(),
                deletedById = notification.DeletedById.ToString()
            },
            cancellationToken);

            return $"ChatRoomId: {notification.ChatRoomId}";
    }
}

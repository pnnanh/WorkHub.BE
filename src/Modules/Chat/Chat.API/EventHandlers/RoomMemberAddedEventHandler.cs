using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;
using SharedKernel.Interfaces;

namespace Chat.API.EventHandlers;

internal sealed class RoomMemberAddedEventHandler : IdempotentDomainEventHandler<RoomMemberAddedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly IUserIdentityIntegrationService _userIdentityService;

    public RoomMemberAddedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<RoomMemberAddedEventHandler> logger,
        IUserIdentityIntegrationService userIdentityService)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
        _userIdentityService = userIdentityService;
    }

    protected override async Task<string> HandleCoreAsync(RoomMemberAddedDomainEvent notification, CancellationToken cancellationToken)
    {
        var roomId = notification.ChatRoomId.ToString();
        var userId = notification.UserId.ToString();

        var userInfo = await _userIdentityService.GetByIdAsync(notification.UserId, cancellationToken);
        var userName = userInfo is not null
            ? $"{userInfo.FirstName} {userInfo.LastName}".Trim()
            : string.Empty;

        await _hubContext.Clients.Group(roomId).SendAsync(
            "MemberAdded",
            new
            {
                roomId,
                userId,
                userName,
                timestamp = DateTime.UtcNow
            },
            cancellationToken);

            return $"ChatRoomId: {notification.ChatRoomId}, UserId: {notification.UserId}";
    }
}

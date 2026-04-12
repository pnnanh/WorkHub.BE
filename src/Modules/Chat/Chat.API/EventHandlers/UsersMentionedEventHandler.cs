using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class UsersMentionedEventHandler : IdempotentDomainEventHandler<UsersMentionedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public UsersMentionedEventHandler(
        IHubContext<ChatHub> hubContext,
        IIdempotencyStore idempotency,
        ILogger<UsersMentionedEventHandler> logger)
        : base(idempotency, logger)
    {
        _hubContext = hubContext;
    }

    protected override async Task<string> HandleCoreAsync(UsersMentionedDomainEvent notification, CancellationToken cancellationToken)
    {
        foreach (var mentionedUserId in notification.MentionedUserIds)
        {
            await _hubContext.Clients.User(mentionedUserId.ToString()).SendAsync(
                "Mentioned",
                new
                {
                    messageId = notification.MessageId.ToString(),
                    chatRoomId = notification.ChatRoomId.ToString(),
                    senderId = notification.SenderId.ToString(),
                    timestamp = DateTime.UtcNow
                },
                cancellationToken);
        }

            return $"ChatRoomId: {notification.ChatRoomId}, MessageId: {notification.MessageId}, MentionedUsers: {notification.MentionedUserIds.Count}";
    }
}

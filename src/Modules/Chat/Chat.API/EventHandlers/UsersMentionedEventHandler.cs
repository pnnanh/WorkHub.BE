using BuildingBlocks.Domain;
using Microsoft.AspNetCore.SignalR;
using Chat.API.Hubs;
using Chat.Domain.Events;

namespace Chat.API.EventHandlers;

internal sealed class UsersMentionedEventHandler : IDomainEventHandler<UsersMentionedDomainEvent>
{
    private readonly IHubContext<ChatHub> _hubContext;

    public UsersMentionedEventHandler(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task Handle(UsersMentionedDomainEvent notification, CancellationToken cancellationToken)
    {
        // Notify each mentioned user individually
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
    }
}

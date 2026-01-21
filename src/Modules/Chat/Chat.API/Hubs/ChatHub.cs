using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chat.API.Hubs;

[Authorize]
public sealed class ChatHub : Hub
{
    public async System.Threading.Tasks.Task JoinRoom(string roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
    }

    public async System.Threading.Tasks.Task LeaveRoom(string roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
    }

    public async System.Threading.Tasks.Task SendMessageToRoom(string roomId, string message)
    {
        await Clients.Group(roomId).SendAsync("ReceiveMessage", Context.User?.Identity?.Name, message);
    }

    public async System.Threading.Tasks.Task NotifyTyping(string roomId)
    {
        await Clients.OthersInGroup(roomId).SendAsync("UserTyping", Context.User?.Identity?.Name);
    }

    /// <summary>
    /// Broadcasts to all clients in a room that a member has been added
    /// </summary>
    public async System.Threading.Tasks.Task MemberAddedToRoom(string roomId, string userId, string userName)
    {
        await Clients.Group(roomId).SendAsync("MemberAdded", new
        {
            roomId,
            userId,
            userName,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Broadcasts to all clients in a room that a member has been removed
    /// </summary>
    public async System.Threading.Tasks.Task RoomMemberRemoved(string roomId, string userId, string userName)
    {
        await Clients.Group(roomId).SendAsync("MemberRemoved", new
        {
            roomId,
            userId,
            userName,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Broadcasts to all clients in a room that a member has left
    /// </summary>
    public async System.Threading.Tasks.Task RoomMemberLeft(string roomId, string userId, string userName)
    {
        await Clients.Group(roomId).SendAsync("MemberLeft", new
        {
            roomId,
            userId,
            userName,
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Broadcasts to all clients in a room that messages have been read
    /// </summary>
    public async System.Threading.Tasks.Task RoomMessagesRead(string roomId, string userId, string lastReadMessageId)
    {
        await Clients.Group(roomId).SendAsync("MessagesRead", new
        {
            roomId,
            userId,
            lastReadMessageId,
            timestamp = DateTime.UtcNow
        });
    }
}

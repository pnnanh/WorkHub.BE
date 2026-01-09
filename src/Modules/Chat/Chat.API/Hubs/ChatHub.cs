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
}

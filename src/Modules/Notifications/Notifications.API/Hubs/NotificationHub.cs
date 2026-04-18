using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Notifications.Application.Commands.MarkAllAsRead;
using Notifications.Application.Commands.MarkAsRead;
using Notifications.Application.Queries.GetUnreadCount;
using SharedKernel.Interfaces;

namespace Notifications.API.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
    private readonly IRequestSender _sender;
    private readonly ICurrentUserService _currentUserService;

    public NotificationHub(IRequestSender sender, ICurrentUserService currentUserService)
    {
        _sender = sender;
        _currentUserService = currentUserService;
    }

    public async System.Threading.Tasks.Task JoinUserGroup(string userId)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            throw new HubException("User not authenticated");

        if (!Guid.TryParse(userId, out var requestedUserId) || requestedUserId != currentUserId)
            throw new HubException("You can only join your own notification group");

        await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{userId}");
    }

    public async System.Threading.Tasks.Task LeaveUserGroup(string userId)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            throw new HubException("User not authenticated");

        if (!Guid.TryParse(userId, out var requestedUserId) || requestedUserId != currentUserId)
            throw new HubException("You can only leave your own notification group");

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user-{userId}");
    }

    public async Task<int> GetUnreadCount()
    {
        if (_currentUserService.UserId is not { } currentUserId)
            throw new HubException("User not authenticated");

        var result = await _sender.Send(new GetUnreadCountQuery(currentUserId));

        return result.IsSuccess ? result.Value : 0;
    }

    public async Task<bool> MarkAsRead(Guid notificationId)
    {
        var result = await _sender.Send(new MarkAsReadCommand(notificationId));

        return result.IsSuccess;
    }

    public async Task<bool> MarkAllAsRead()
    {
        var result = await _sender.Send(new MarkAllAsReadCommand());

        return result.IsSuccess;
    }
}

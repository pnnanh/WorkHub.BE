namespace WebApi.Hubs.Services;

using Chat.API.Hubs;
using Microsoft.AspNetCore.SignalR;
using Notifications.API.Hubs;
using SharedKernel.Interfaces;

/// <summary>
/// Terminates all SignalR WebSocket connections for a user.
/// Sends ForceDisconnect event first (graceful), then tracks removal.
/// This ensures sessions are terminated when token is revoked or user is deactivated.
/// </summary>
public sealed class SignalRSessionTerminator : ISessionTerminator
{
    private readonly IHubContext<ChatHub> _chatHubContext;
    private readonly IHubContext<NotificationHub> _notificationHubContext;
    private readonly IConnectionTracker _connectionTracker;
    private readonly ILogger<SignalRSessionTerminator> _logger;

    public SignalRSessionTerminator(
        IHubContext<ChatHub> chatHubContext,
        IHubContext<NotificationHub> notificationHubContext,
        IConnectionTracker connectionTracker,
        ILogger<SignalRSessionTerminator> logger)
    {
        _chatHubContext = chatHubContext;
        _notificationHubContext = notificationHubContext;
        _connectionTracker = connectionTracker;
        _logger = logger;
    }

    public async Task TerminateUserSessionsAsync(
        Guid userId, string reason, CancellationToken cancellationToken = default)
    {
        var userIdStr = userId.ToString();

        try
        {
            // 1. Send graceful disconnect notification to user's connections via both hubs
            await _chatHubContext.Clients.User(userIdStr)
                .SendAsync("ForceDisconnect", reason, cancellationToken);
            await _notificationHubContext.Clients.User(userIdStr)
                .SendAsync("ForceDisconnect", reason, cancellationToken);

            // 2. Remove all tracked connections for this user
            var connectionIds = await _connectionTracker.GetConnectionsAsync(userIdStr, cancellationToken);
            foreach (var connectionId in connectionIds)
            {
                await _connectionTracker.RemoveConnectionAsync(userIdStr, connectionId, cancellationToken);
            }

            if (connectionIds.Any())
            {
                _logger.LogInformation(
                    "Terminated {ConnectionCount} WebSocket sessions for user {UserId}. Reason: {Reason}",
                    connectionIds.Count, userId, reason);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error terminating sessions for user {UserId}: {Reason}",
                userId, reason);
        }
    }
}

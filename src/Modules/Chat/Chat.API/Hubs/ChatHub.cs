using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.Extensions.Logging;
using SharedKernel.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chat.Application.Commands.SendMessage;
using Chat.Application.Queries.GetRoom;
using System.Collections.Concurrent;

namespace Chat.API.Hubs;

[Authorize]
public sealed class ChatHub : Hub
{
    private static readonly TimeSpan TypingDebounceInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan TypingEvictionAge = TimeSpan.FromMinutes(5);
    private static readonly ConcurrentDictionary<string, DateTime> LastTypingSignals = new(StringComparer.Ordinal);

    private readonly IConnectionTracker _connectionTracker;
    private readonly IRequestSender _sender;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        IConnectionTracker connectionTracker,
        IRequestSender sender,
        ILogger<ChatHub> logger)
    {
        _connectionTracker = connectionTracker;
        _sender = sender;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId != null)
            {
                await _connectionTracker.AddConnectionAsync(
                    userId,
                    Context.ConnectionId);

                // Broadcast online state only when this is the user's first active connection.
                var connections = await _connectionTracker.GetConnectionsAsync(userId);
                if (connections.Count == 1)
                {
                    await Clients.Others.SendAsync("UserOnline", new
                    {
                        UserId = userId,
                        ConnectionId = Context.ConnectionId,
                        Timestamp = DateTime.UtcNow
                    });
                }

                _logger.LogInformation(
                    "User {UserId} connected with connection {ConnectionId}",
                    userId, Context.ConnectionId);
            }

            await base.OnConnectedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in OnConnectedAsync");
            // Don't throw - allow connection to continue
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId != null)
            {
                await _connectionTracker.RemoveConnectionAsync(
                    userId,
                    Context.ConnectionId);

                // Check if user is completely offline
                var isOnline = await _connectionTracker.IsUserOnlineAsync(userId);

                if (!isOnline)
                {
                    // Broadcast user offline
                    await Clients.Others.SendAsync("UserOffline", new
                    {
                        UserId = userId,
                        Timestamp = DateTime.UtcNow,
                        LastSeen = DateTime.UtcNow
                    });
                }

                _logger.LogInformation(
                    "User {UserId} disconnected from {ConnectionId}. Still online: {IsOnline}",
                    userId, Context.ConnectionId, isOnline);
            }

            await base.OnDisconnectedAsync(exception);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in OnDisconnectedAsync");
        }
    }

    public async Task JoinRoom(string roomId)
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null || !Guid.TryParse(userId, out _))
                throw new HubException("User not authenticated");

            if (!Guid.TryParse(roomId, out var roomGuid))
                throw new HubException("Invalid room ID");

            var result = await _sender.Send(new GetRoomQuery(roomGuid));

            if (result.IsFailure)
                throw new HubException("You are not a member of this chat room");

            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
            
            _logger.LogInformation(
                "Connection {ConnectionId} joined room {RoomId}",
                Context.ConnectionId, roomId);
        }
        catch (HubException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error joining room {RoomId}", roomId);
            throw;
        }
    }

    public async Task LeaveRoom(string roomId)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
            
            _logger.LogInformation(
                "Connection {ConnectionId} left room {RoomId}",
                Context.ConnectionId, roomId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error leaving room {RoomId}", roomId);
            throw;
        }
    }

    public async Task SendMessage(SendMessageRequest request)
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                await SendMessageFailedAsync(
                    ErrorCodes.AuthUnauthorized,
                    "Unauthorized",
                    request.TemporaryId);
                return;
            }

            var result = await _sender.Send(
                new SendMessageCommand(
                    request.RoomId,
                    request.Content,
                    null,
                    request.ParentMessageId));

            if (result.IsFailure)
            {
                await SendMessageFailedAsync(
                    result.Error.Code,
                    result.Error.Message,
                    request.TemporaryId);

                _logger.LogWarning(
                    "Failed to persist message in room {RoomId} by user {UserId}. ErrorCode: {ErrorCode}",
                    request.RoomId,
                    userId,
                    result.Error.Code);
                return;
            }

            var messageId = result.Value;
            var timestamp = DateTime.UtcNow;

            // Broadcast to room
            await Clients.Group(request.RoomId.ToString()).SendAsync(
                "ReceiveMessage",
                new
                {
                    MessageId = messageId,
                    RoomId = request.RoomId,
                    Content = request.Content,
                    SenderId = userId,
                    SenderName = GetSenderDisplayName(),
                    CreatedAt = timestamp,
                    TemporaryId = request.TemporaryId
                });

            _logger.LogInformation(
                "Message {MessageId} sent to room {RoomId} by user {UserId}",
                messageId, request.RoomId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending message to room {RoomId}", request.RoomId);

            await SendMessageFailedAsync(
                ErrorCodes.GeneralInternalError,
                "Failed to send message",
                request.TemporaryId);
        }
    }

    private Task SendMessageFailedAsync(string errorCode, string errorMessage, string? temporaryId)
    {
        return Clients.Caller.SendAsync("MessageFailed", new
        {
            Error = errorMessage,
            ErrorCode = errorCode,
            // Keep legacy key for backward compatibility with existing FE listeners.
            Code = errorCode,
            TemporaryId = temporaryId
        });
    }

    private string GetSenderDisplayName()
    {
        var given  = Context.User?.FindFirst(JwtRegisteredClaimNames.GivenName)?.Value ?? string.Empty;
        var family = Context.User?.FindFirst(JwtRegisteredClaimNames.FamilyName)?.Value ?? string.Empty;
        var fullName = $"{given} {family}".Trim();
        return string.IsNullOrEmpty(fullName) ? "Unknown" : fullName;
    }

    public async Task NotifyTyping(string roomId)
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return;
            }

            var throttleKey = $"{roomId}:{userId}";
            var now = DateTime.UtcNow;
            if (LastTypingSignals.TryGetValue(throttleKey, out var lastSignalAt)
                && now - lastSignalAt < TypingDebounceInterval)
            {
                return;
            }

            LastTypingSignals[throttleKey] = now;
            var userName = GetSenderDisplayName();
            
            await Clients.OthersInGroup(roomId).SendAsync("UserTyping", new
            {
                UserId = userId,
                UserName = userName,
                RoomId = roomId,
                Timestamp = DateTime.UtcNow
            });

            // Evict stale entries to prevent unbounded memory growth.
            var cutoff = now - TypingEvictionAge;
            foreach (var key in LastTypingSignals.Keys)
            {
                if (LastTypingSignals.TryGetValue(key, out var ts) && ts < cutoff)
                    LastTypingSignals.TryRemove(key, out _);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in NotifyTyping");
        }
    }

    public async Task StopTyping(string roomId)
    {
        try
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userId))
                return;

            var throttleKey = $"{roomId}:{userId}";
            LastTypingSignals.TryRemove(throttleKey, out _);

            var userName = GetSenderDisplayName();
            await Clients.OthersInGroup(roomId).SendAsync("TypingStopped", new
            {
                UserName = userName,
                UserId = userId,
                RoomId = roomId,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in StopTyping");
        }
    }

    
    private async Task MemberAddedToRoom(string roomId, string userId, string userName)
    {
        try
        {
            await Clients.Group(roomId).SendAsync("MemberAdded", new
            {
                roomId,
                userId,
                userName,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MemberAddedToRoom");
        }
    }

    /// <summary>
    /// Broadcasts to all clients in a room that a member has been removed
    /// </summary>
    private async Task RoomMemberRemoved(string roomId, string userId, string userName)
    {
        try
        {
            await Clients.Group(roomId).SendAsync("MemberRemoved", new
            {
                roomId,
                userId,
                userName,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RoomMemberRemoved");
        }
    }

    /// <summary>
    /// Broadcasts to all clients in a room that a member has left
    /// </summary>
    private async Task RoomMemberLeft(string roomId, string userId, string userName)
    {
        try
        {
            await Clients.Group(roomId).SendAsync("MemberLeft", new
            {
                roomId,
                userId,
                userName,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RoomMemberLeft");
        }
    }

    /// <summary>
    /// Broadcasts to all clients in a room that messages have been read
    /// </summary>
    public async Task RoomMessagesRead(string roomId, string userId, string lastReadMessageId)
    {
        try
        {
            await Clients.Group(roomId).SendAsync("MessagesRead", new
            {
                roomId,
                userId,
                lastReadMessageId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RoomMessagesRead");
        }
    }
}

/// <summary>
/// Request model for sending messages
/// </summary>
public record SendMessageRequest(
    Guid RoomId,
    string Content,
    string? TemporaryId,
    Guid? ParentMessageId = null); // For client-side optimistic updates


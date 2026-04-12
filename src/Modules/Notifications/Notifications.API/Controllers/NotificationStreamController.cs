using System.Threading.Channels;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Infrastructure.Realtime;
using System.Security.Claims;
using Notifications.API.Responses;

namespace Notifications.API.Controllers;

[ApiController]
[Route("api/v1/notifications/stream")]
[Authorize]
public class NotificationStreamController : ControllerBase
{
    private readonly INotificationPushService _pushService;
    private readonly ILogger<NotificationStreamController> _logger;

    public NotificationStreamController(
        INotificationPushService pushService,
        ILogger<NotificationStreamController> logger)
    {
        _pushService = pushService;
        _logger = logger;
    }

    /// <summary>
    /// Server-Sent Events (SSE) endpoint for real-time notifications
    /// Keeps connection open and pushes notifications as they arrive
    /// </summary>
    /// <response code="200">SSE stream established</response>
    [HttpGet("stream")]
    [ProducesResponseType(200)]
    public async Task StreamNotifications(CancellationToken ct)
    {
        // Configure response for SSE
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["Connection"] = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // Disable nginx buffering

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            _logger.LogWarning("Invalid user ID in token");
            Response.StatusCode = 401;
            return;
        }

        // Bound per-connection queue to avoid unbounded memory growth for slow clients.
        var channel = Channel.CreateBounded<NotificationData>(new BoundedChannelOptions(100)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropOldest
        });

        try
        {
            _logger.LogInformation(
                "Starting notification stream for user {UserId}",
                userId);

            // Send initial connection success message
            await WriteSSEMessageAsync(
                "connected",
                new NotificationStreamConnectionDto(
                    userId,
                    DateTime.UtcNow,
                    "Notification stream established"),
                ct);

            // Subscribe to notifications
            _ = _pushService.SubscribeAsync(
                userId,
                channel.Writer,
                ct);

            // Send heartbeat every 30 seconds to keep connection alive
            _ = Task.Run(async () =>
            {
                using var heartbeatTimer = new PeriodicTimer(TimeSpan.FromSeconds(30));
                while (await heartbeatTimer.WaitForNextTickAsync(ct))
                {
                    try
                    {
                        var heartbeatBytes = Encoding.UTF8.GetBytes(": heartbeat\n\n");
                        await Response.Body.WriteAsync(heartbeatBytes, ct);
                        await Response.Body.FlushAsync(ct);
                        
                        _logger.LogDebug(
                            "Sent heartbeat to user {UserId}",
                            userId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "Failed to send heartbeat to user {UserId}",
                            userId);
                        break;
                    }
                }
            }, ct);

            // Stream notifications
            await foreach (var notification in channel.Reader.ReadAllAsync(ct))
            {
                try
                {
                    await WriteSSEMessageAsync("notification", notification, ct);
                    
                    _logger.LogInformation(
                        "Streamed notification {NotificationId} to user {UserId}",
                        notification.Id, userId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Failed to send notification {NotificationId} to user {UserId}",
                        notification.Id, userId);
                    break;
                }
            }

            _logger.LogInformation(
                "Notification stream ended for user {UserId}",
                userId);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation(
                "Notification stream cancelled for user {UserId}",
                userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error in notification stream for user {UserId}",
                userId);

            try
            {
                await WriteSSEMessageAsync(
                    "error",
                    new NotificationStreamErrorDto("Stream error occurred", DateTime.UtcNow),
                    ct);
            }
            catch
            {
                // Ignore - connection likely closed
            }
        }
        finally
        {
            channel.Writer.Complete();
            
            _logger.LogInformation(
                "Notification stream cleanup completed for user {UserId}",
                userId);
        }
    }

    /// <summary>
    /// Helper method to write SSE formatted messages
    /// </summary>
    private async Task WriteSSEMessageAsync(
        string eventType,
        object data,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var message = $"event: {eventType}\ndata: {json}\n\n";
        var messageBytes = Encoding.UTF8.GetBytes(message);
        
        await Response.Body.WriteAsync(messageBytes, ct);
        await Response.Body.FlushAsync(ct);
    }
}


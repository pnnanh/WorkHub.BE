using Infrastructure.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace WebApi.Realtime;

/// <summary>
/// Applies per-user/per-method rate limiting for SignalR hub invocations.
/// Uses distributed limiter so limits are consistent across instances.
/// </summary>
public sealed class HubRateLimitingFilter : IHubFilter
{
    private static readonly TimeSpan OneMinuteWindow = TimeSpan.FromMinutes(1);

    private readonly IDistributedRateLimiter _rateLimiter;
    private readonly DistributedRateLimitOptions _options;
    private readonly ILogger<HubRateLimitingFilter> _logger;

    public HubRateLimitingFilter(
        IDistributedRateLimiter rateLimiter,
        IOptions<DistributedRateLimitOptions> options,
        ILogger<HubRateLimitingFilter> logger)
    {
        _rateLimiter = rateLimiter;
        _options = options.Value;
        _logger = logger;
    }

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var (limitName, maxRequests) = ResolveLimit(invocationContext.HubMethodName);
        var clientId = GetClientIdentifier(invocationContext.Context);

        var result = await _rateLimiter.CheckRateLimitAsync(
            clientId,
            limitName,
            maxRequests,
            OneMinuteWindow,
            invocationContext.Context.ConnectionAborted);

        if (!result.IsAllowed)
        {
            var retryAfter = result.RetryAfterSeconds ?? 60;

            _logger.LogWarning(
                "SignalR rate limit exceeded. Client: {ClientId}, Method: {Method}, Requests: {Current}/{Limit}, RetryAfter: {RetryAfter}s",
                clientId,
                invocationContext.HubMethodName,
                result.CurrentCount,
                result.Limit,
                retryAfter);

            throw new HubException($"Rate limit exceeded for {invocationContext.HubMethodName}. Retry after {retryAfter} seconds.");
        }

        return await next(invocationContext);
    }

    private (string LimitName, int MaxRequests) ResolveLimit(string methodName)
    {
        return methodName switch
        {
            nameof(Chat.API.Hubs.ChatHub.NotifyTyping) => ("hub-chat-typing", Math.Max(120, _options.ChatRequestsPerMinute * 2)),
            nameof(Chat.API.Hubs.ChatHub.SendMessage) => ("hub-chat-send-message", Math.Max(30, _options.ChatRequestsPerMinute)),
            nameof(Chat.API.Hubs.ChatHub.JoinRoom) => ("hub-chat-join-room", 120),
            nameof(Chat.API.Hubs.ChatHub.LeaveRoom) => ("hub-chat-leave-room", 120),
            nameof(Notifications.API.Hubs.NotificationHub.JoinUserGroup) => ("hub-notifications-join-group", 120),
            nameof(Notifications.API.Hubs.NotificationHub.LeaveUserGroup) => ("hub-notifications-leave-group", 120),
            _ => ("hub-default", Math.Max(60, _options.DefaultRequestsPerMinute))
        };
    }

    private static string GetClientIdentifier(HubCallerContext context)
    {
        var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return $"user:{userId}";
        }

        return $"connection:{context.ConnectionId}";
    }
}
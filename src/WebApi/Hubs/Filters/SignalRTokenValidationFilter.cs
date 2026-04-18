namespace WebApi.Hubs.Filters;

using System.Security.Claims;
using Infrastructure.Security;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Validates JWT token status on every SignalR hub method invocation.
/// Checks both individual token blacklist and user-level token blacklist.
/// Backup safety net — primary disconnection is via ForceDisconnect event from SessionTerminator.
/// </summary>
public sealed class SignalRTokenValidationFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var httpContext = invocationContext.Context.GetHttpContext();
        if (httpContext is null)
            return await next(invocationContext);

        var tokenBlacklist = httpContext.RequestServices
            .GetRequiredService<ITokenBlacklistService>();

        // Extract token from query string (SignalR) or Authorization header
        var token = httpContext.Request.Query["access_token"].FirstOrDefault()
            ?? httpContext.Request.Headers.Authorization
                .FirstOrDefault()?.Replace("Bearer ", "");

        if (string.IsNullOrEmpty(token))
        {
            invocationContext.Context.Abort();
            return null;
        }

        // Check individual token blacklist
        if (await tokenBlacklist.IsBlacklistedAsync(token, httpContext.RequestAborted))
        {
            invocationContext.Context.Abort();
            return null;
        }

        // Check user-level blacklist (password change, deactivation, etc.)
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var tokenIssuedAt = GetTokenIssuedAt(httpContext.User);
            if (tokenIssuedAt.HasValue &&
                await tokenBlacklist.AreUserTokensBlacklistedAsync(userId, tokenIssuedAt.Value, httpContext.RequestAborted))
            {
                invocationContext.Context.Abort();
                return null;
            }
        }

        return await next(invocationContext);
    }

    /// <summary>
    /// Extracts token issued-at timestamp ("iat") from JWT claims.
    /// </summary>
    private static DateTime? GetTokenIssuedAt(ClaimsPrincipal user)
    {
        var iatClaim = user.FindFirst("iat")?.Value;
        if (long.TryParse(iatClaim, out var unixTime))
            return DateTimeOffset.FromUnixTimeSeconds(unixTime).UtcDateTime;
        return null;
    }
}

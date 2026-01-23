using Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;

namespace WebApi.Middlewares;

/// <summary>
/// Validates JWT tokens against blacklist
/// Runs after authentication but before authorization
/// </summary>
public sealed class TokenValidationMiddleware
{
    private readonly RequestDelegate _next;

    public TokenValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITokenBlacklistService tokenBlacklist)
    {
        // Skip if not authenticated
        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            await _next(context);
            return;
        }

        // Get token from Authorization header
        var token = context.Request.Headers.Authorization.FirstOrDefault()?.Split(" ").Last();
        if (string.IsNullOrEmpty(token))
        {
            await _next(context);
            return;
        }

        // Check if token is blacklisted
        if (await tokenBlacklist.IsBlacklistedAsync(token))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "TokenRevoked",
                message = "This token has been revoked. Please login again."
            });
            return;
        }

        // Check if all user tokens are blacklisted (e.g., password change)
        var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var tokenIssuedAt = GetTokenIssuedAt(token);
            if (tokenIssuedAt.HasValue && await tokenBlacklist.AreUserTokensBlacklistedAsync(userId, tokenIssuedAt.Value))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "TokenRevoked",
                    message = "Your session has been invalidated. Please login again."
                });
                return;
            }
        }

        await _next(context);
    }

    private static DateTime? GetTokenIssuedAt(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);
            return jwtToken.IssuedAt;
        }
        catch
        {
            return null;
        }
    }
}

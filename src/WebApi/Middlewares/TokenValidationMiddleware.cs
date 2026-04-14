using BuildingBlocks.Api;
using BuildingBlocks.Results;
using Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using DomainError = BuildingBlocks.Results.Error;
using DomainErrorCodes = BuildingBlocks.Results.ErrorCodes;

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

    public async Task InvokeAsync(
        HttpContext context,
        ITokenBlacklistService tokenBlacklist,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        // Skip if not authenticated
        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            await _next(context);
            return;
        }

        // Get token from Authorization header or SignalR query string fallback.
        var token = context.Request.Headers.Authorization.FirstOrDefault()?.Split(" ").Last();
        if (string.IsNullOrWhiteSpace(token))
        {
            token = context.Request.Query["access_token"].FirstOrDefault();
        }

        if (string.IsNullOrEmpty(token))
        {
            await _next(context);
            return;
        }

        // Check if token is blacklisted
        if (await tokenBlacklist.IsBlacklistedAsync(token))
        {
            var error = DomainError.Unauthorized(
                DomainErrorCodes.AuthTokenRevoked,
                "This token has been revoked. Please login again.");

            await WriteProblemAsync(context, error);
            return;
        }

        // Check if all user tokens are blacklisted (e.g., password change)
        var userIdClaim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdClaim, out var userId))
        {
            var tokenIssuedAt = GetTokenIssuedAt(context.User);
            if (tokenIssuedAt.HasValue && await tokenBlacklist.AreUserTokensBlacklistedAsync(userId, tokenIssuedAt.Value))
            {
                var error = DomainError.Unauthorized(
                    DomainErrorCodes.AuthSessionInvalidated,
                    "Your session has been invalidated. Please login again.");

                await WriteProblemAsync(context, error);
                return;
            }

            var user = await userIdentityIntegrationService.GetByIdAsync(userId, context.RequestAborted);
            if (user is null || user.Status != UserStatus.Active)
            {
                var error = DomainError.Unauthorized(
                    DomainErrorCodes.AuthSessionInvalidated,
                    "Your account session is no longer valid. Please login again.");

                await WriteProblemAsync(context, error);
                return;
            }
        }

        await _next(context);
    }

    /// <summary>
    /// Reads the <c>iat</c> (issued-at) claim directly from the already-decoded
    /// <see cref="System.Security.Claims.ClaimsPrincipal"/> — no JWT re-parsing required.
    /// </summary>
    private static DateTime? GetTokenIssuedAt(System.Security.Claims.ClaimsPrincipal user)
    {
        var iatClaim = user.FindFirst("iat")?.Value;
        if (long.TryParse(iatClaim, out var iat))
        {
            return DateTimeOffset.FromUnixTimeSeconds(iat).UtcDateTime;
        }
        return null;
    }

    private static async Task WriteProblemAsync(HttpContext context, DomainError error)
    {
        var result = ResultExtensions.ToProblemDetails(error);
        context.Response.StatusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;

        if (result.Value is ProblemDetails problemDetails)
        {
            problemDetails.Instance = context.Request.Path;
            problemDetails.Extensions["traceId"] = context.TraceIdentifier;
            problemDetails.Extensions["timestamp"] = DateTime.UtcNow;
            await context.Response.WriteAsJsonAsync(problemDetails, context.RequestAborted);
            return;
        }

        await context.Response.WriteAsJsonAsync(result.Value, context.RequestAborted);
    }
}

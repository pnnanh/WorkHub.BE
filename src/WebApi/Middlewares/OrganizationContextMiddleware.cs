using Microsoft.AspNetCore.Mvc;
using SharedKernel.Interfaces;

namespace WebApi.Middlewares;

public sealed class OrganizationContextMiddleware
{
    private static readonly string[] ExemptPrefixes =
    [
        "/api/v1/auth",
        "/api/v1/users/me",
        "/api/v1/notifications",
        "/api/v1/admin",
        "/graphql",
        "/health",
        "/swagger",
        "/hubs"
    ];

    private readonly RequestDelegate _next;
    private readonly IHostEnvironment _environment;

    public OrganizationContextMiddleware(RequestDelegate next, IHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IOrganizationContext organizationContext,
        IOrganizationMembershipIntegrationService organizationMembership,
        ICurrentUserService currentUser)
    {
        var authType = context.User?.Identity?.AuthenticationType;
        if (string.Equals(authType, "Test", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (_environment.IsEnvironment("Testing"))
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;

        if (IsExempt(path) || !currentUser.IsAuthenticated)
        {
            await _next(context);
            return;
        }

        if (!TryGetOrganizationId(context, out var organizationId))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Missing Organization Context",
                Detail = "X-Organization-Id header is required for this endpoint.",
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1"
            }, context.RequestAborted);
            return;
        }

        if (currentUser.UserId is not { } userId)
        {
            await _next(context);
            return;
        }

        var isMember = await organizationMembership.IsUserMemberOfOrganizationAsync(
            organizationId,
            userId,
            context.RequestAborted);

        if (!isMember)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Organization Access Denied",
                Detail = "You are not a member of this organization.",
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3"
            }, context.RequestAborted);
            return;
        }

        organizationContext.SetOrganizationId(organizationId);
        await _next(context);
    }

    private static bool IsExempt(string path)
    {
        return ExemptPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    private static bool TryGetOrganizationId(HttpContext context, out Guid organizationId)
    {
        if (context.Request.Headers.TryGetValue("X-Organization-Id", out var headerValue)
            && Guid.TryParse(headerValue.FirstOrDefault(), out organizationId))
        {
            return true;
        }

        if (context.Request.RouteValues.TryGetValue("organizationId", out var routeValue)
            && routeValue is string routeString
            && Guid.TryParse(routeString, out organizationId))
        {
            return true;
        }

        if (context.Request.Query.TryGetValue("organizationId", out var queryValue)
            && Guid.TryParse(queryValue.FirstOrDefault(), out organizationId))
        {
            return true;
        }

        organizationId = Guid.Empty;
        return false;
    }
}

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace WebApi.Middlewares;

/// <summary>
/// Adds security headers to all responses.
/// Implements OWASP security best practices.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _isDevelopment;

    public SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
    {
        _next = next;
        _isDevelopment = environment.IsDevelopment();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Remove server identification headers
        context.Response.Headers.Remove("Server");
        context.Response.Headers.Remove("X-Powered-By");

        // Content-Security-Policy
        // Developer tools (Swagger UI at /swagger, GraphQL Banana Cake Pop at /graphql)
        // serve HTML with inline scripts but are only enabled in Development.
        // All other responses are pure JSON/binary — a strict 'none' baseline applies.
        context.Response.Headers.Append("Content-Security-Policy", BuildCsp(context));

        // X-Content-Type-Options - prevents MIME type sniffing
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

        // X-Frame-Options - prevents clickjacking
        context.Response.Headers.Append("X-Frame-Options", "DENY");

        // X-XSS-Protection - enables XSS filter in legacy browsers
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

        // Referrer-Policy - controls referrer information
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions-Policy - restricts access to browser features
        context.Response.Headers.Append("Permissions-Policy",
            "geolocation=(), " +
            "microphone=(), " +
            "camera=(), " +
            "payment=(), " +
            "usb=()");

        // Strict-Transport-Security - forces HTTPS (non-localhost only)
        if (!context.Request.Host.Host.Contains("localhost"))
        {
            context.Response.Headers.Append("Strict-Transport-Security",
                "max-age=31536000; includeSubDomains; preload");
        }

        await _next(context);
    }

    private string BuildCsp(HttpContext context)
    {
        // 'unsafe-inline' and 'unsafe-eval' are required by Swagger UI and Banana Cake Pop.
        // Both tools are gated behind IsDevelopment() in Program.cs, so this path is
        // never reached in production.
        if (_isDevelopment && (
            context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/graphql")))
        {
            return "default-src 'self'; " +
                   "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " +
                   "style-src 'self' 'unsafe-inline'; " +
                   "img-src 'self' data: https:; " +
                   "font-src 'self' data:; " +
                   "connect-src 'self'; " +
                   "frame-ancestors 'none'";
        }

        // Strict API CSP: no scripts, no styles, no embeds.
        // 'connect-src self' allows browsers to make fetch/XHR calls back to this origin.
        return "default-src 'none'; " +
               "connect-src 'self'; " +
               "frame-ancestors 'none'";
    }
}

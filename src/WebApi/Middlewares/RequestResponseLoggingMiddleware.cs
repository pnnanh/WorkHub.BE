using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace WebApi.Middlewares;

/// <summary>
/// Middleware for logging HTTP requests and responses
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
    private readonly RequestResponseLoggingOptions _options;

    public RequestResponseLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestResponseLoggingMiddleware> logger,
        RequestResponseLoggingOptions options)
    {
        _next = next;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip logging for excluded paths
        if (_options.ExcludedPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var requestId = context.TraceIdentifier;

        // Log request
        await LogRequestAsync(context, requestId);

        // Capture original response body stream
        var originalBodyStream = context.Response.Body;

        try
        {
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            // Execute next middleware
            await _next(context);

            stopwatch.Stop();

            // CRITICAL: Reset response stream position before logging
            responseBody.Position = 0;

            // Log response
            await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds, responseBody);

            // CRITICAL: Reset position again before copying back
            responseBody.Position = 0;
            
            // Copy response back to original stream
            await responseBody.CopyToAsync(originalBodyStream);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    private async Task LogRequestAsync(HttpContext context, string requestId)
    {
        var request = context.Request;
        
        var logMessage = new StringBuilder();
        logMessage.AppendLine($"HTTP Request [{requestId}]");
        logMessage.AppendLine($"Method: {request.Method}");
        logMessage.AppendLine($"Path: {request.Path}{request.QueryString}");
        logMessage.AppendLine($"Headers: {GetHeaders(request.Headers)}");

        // Log request body for specific methods
        if (_options.LogRequestBody && 
            (request.Method == "POST" || request.Method == "PUT" || request.Method == "PATCH"))
        {
            request.EnableBuffering();
            var body = await ReadStreamAsync(request.Body);
            request.Body.Position = 0;
            
            if (!string.IsNullOrEmpty(body))
            {
                logMessage.AppendLine($"Body: {TruncateIfNeeded(SanitizePii(body), _options.MaxBodyLength)}");
            }
        }

        _logger.LogInformation(logMessage.ToString());
    }

    private async Task LogResponseAsync(
        HttpContext context, 
        string requestId, 
        long elapsedMs,
        MemoryStream responseBody)
    {
        var response = context.Response;
        
        var logMessage = new StringBuilder();
        logMessage.AppendLine($"HTTP Response [{requestId}]");
        logMessage.AppendLine($"Status: {response.StatusCode}");
        logMessage.AppendLine($"Elapsed: {elapsedMs}ms");

        // Log response body if enabled
        if (_options.LogResponseBody && responseBody.Length > 0)
        {
            responseBody.Position = 0;
            var body = await ReadStreamAsync(responseBody);
            
            if (!string.IsNullOrEmpty(body))
            {
                logMessage.AppendLine($"Body: {TruncateIfNeeded(SanitizePii(body), _options.MaxBodyLength)}");
            }
            
            // CRITICAL FIX: Reset position before copying back to original stream
            responseBody.Position = 0;
        }

        // Log level based on status code
        if (response.StatusCode >= 500)
        {
            _logger.LogError(logMessage.ToString());
        }
        else if (response.StatusCode >= 400)
        {
            _logger.LogWarning(logMessage.ToString());
        }
        else
        {
            _logger.LogInformation(logMessage.ToString());
        }
    }

    private static async Task<string> ReadStreamAsync(Stream stream)
    {
        stream.Position = 0;
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        stream.Position = 0;
        return body;
    }

    private static string GetHeaders(IHeaderDictionary headers)
    {
        var sensitiveHeaders = new[] { "Authorization", "Cookie", "X-API-Key" };
        
        return string.Join(", ", headers
            .Where(h => !sensitiveHeaders.Contains(h.Key))
            .Select(h => $"{h.Key}={h.Value}"));
    }

    private static string TruncateIfNeeded(string text, int maxLength)
    {
        if (text.Length <= maxLength)
            return text;
        
        return text[..maxLength] + "... (truncated)";
    }

    private static readonly Regex SensitiveFieldPattern = new(
        @"(""(?:password|passwd|pwd|secret|token|accessToken|refreshToken|access_token|refresh_token|idToken|id_token|apiKey|api_key|authorization|creditCard|credit_card|cardNumber|card_number|cvv|cvc|ssn|socialSecurity|social_security)""\s*:\s*)""[^""]*""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string SanitizePii(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return body;

        return SensitiveFieldPattern.Replace(body, "$1\"***REDACTED***\"");
    }
}

/// <summary>
/// Configuration options for request/response logging
/// </summary>
public class RequestResponseLoggingOptions
{
    public bool LogRequestBody { get; set; } = true;
    public bool LogResponseBody { get; set; } = false; // Disabled by default for performance
    public int MaxBodyLength { get; set; } = 1000; // Truncate large bodies
    public List<PathString> ExcludedPaths { get; set; } = new()
    {
        "/health",
        "/health/live",
        "/health/ready",
        "/swagger",
        "/_framework"
    };
}

/// <summary>
/// Extension methods for registering the middleware
/// </summary>
public static class RequestResponseLoggingExtensions
{
    public static IServiceCollection AddRequestResponseLogging(
        this IServiceCollection services,
        Action<RequestResponseLoggingOptions>? configure = null)
    {
        var options = new RequestResponseLoggingOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);
        
        return services;
    }

    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}

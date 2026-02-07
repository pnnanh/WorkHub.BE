using BuildingBlocks.Result;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace WebApi.Middlewares;

/// <summary>
/// Global exception handler middleware
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        _logger.LogError(
            exception,
            "An unhandled exception occurred. TraceId: {TraceId}",
            traceId);

        var (statusCode, error) = exception switch
        {
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized,
                BuildingBlocks.Result.Error.Unauthorized(
                    BuildingBlocks.Result.ErrorCodes.AUTH_UNAUTHORIZED,
                    "Unauthorized access")),

            _ => (StatusCodes.Status500InternalServerError,
                BuildingBlocks.Result.Error.Internal(
                    BuildingBlocks.Result.ErrorCodes.GENERAL_INTERNAL_ERROR,
                    "An internal server error occurred"))
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(error.Type),
            Detail = error.Message,
            Instance = httpContext.Request.Path,
            Extensions =
            {
                ["traceId"] = traceId,
                ["errorCode"] = error.Code,
                ["timestamp"] = DateTime.UtcNow
            }
        };

        // Add metadata if available
        if (error.Metadata != null && error.Metadata.Any())
        {
            problemDetails.Extensions["metadata"] = error.Metadata;
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }

    private static string GetTitle(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => "Validation Error",
        ErrorType.NotFound => "Resource Not Found",
        ErrorType.Conflict => "Conflict",
        ErrorType.Unauthorized => "Unauthorized",
        ErrorType.Forbidden => "Forbidden",
        ErrorType.Internal => "Internal Server Error",
        _ => "Error"
    };
}


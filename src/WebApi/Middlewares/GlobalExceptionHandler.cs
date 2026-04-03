using BuildingBlocks.Results;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using DomainError = BuildingBlocks.Results.Error;
using DomainErrorCodes = BuildingBlocks.Results.ErrorCodes;
using KeyNotFound = System.Collections.Generic.KeyNotFoundException;

namespace WebApi.Middlewares;

/// <summary>
/// Global exception handler â€” single authoritative handler for all paths (MVC, GraphQL, Minimal API).
/// Covers all exception types previously split across GlobalExceptionFilter (now removed) and this handler.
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

        // Validation errors are expected; log at Warning to reduce noise
        if (exception is ValidationException validationEx)
        {
            _logger.LogWarning(
                "Validation failed for {Method} {Path}. TraceId: {TraceId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                traceId);

            var errors = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Instance = httpContext.Request.Path,
                Extensions =
                {
                    ["errorCode"] = DomainErrorCodes.ValidationFailed,
                    ["traceId"] = traceId,
                    ["timestamp"] = DateTime.UtcNow
                }
            };

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);
            return true;
        }

        _logger.LogError(
            exception,
            "Unhandled exception for {Method} {Path}. TraceId: {TraceId}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            traceId);

        var (statusCode, error) = exception switch
        {
            KeyNotFound => (StatusCodes.Status404NotFound,
                DomainError.NotFound(DomainErrorCodes.GeneralNotFound, exception.Message)),

            InvalidOperationException => (StatusCodes.Status400BadRequest,
                DomainError.Validation(DomainErrorCodes.GeneralBadRequest, exception.Message)),

            // 401 Unauthorized â€” not authenticated. (403 Forbidden handled separately via ForbidResult)
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized,
                DomainError.Unauthorized(DomainErrorCodes.AuthUnauthorized, "Unauthorized access")),

            _ => (StatusCodes.Status500InternalServerError,
                DomainError.Internal(DomainErrorCodes.GeneralInternalError, "An internal server error occurred"))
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

        if (error.Metadata != null && error.Metadata.Count != 0)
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


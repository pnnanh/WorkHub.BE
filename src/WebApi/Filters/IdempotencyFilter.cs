using BuildingBlocks.Api;
using BuildingBlocks.Results;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Distributed;
using DomainError = BuildingBlocks.Results.Error;
using DomainErrorCodes = BuildingBlocks.Results.ErrorCodes;

namespace WebApi.Filters;

/// <summary>
/// Filter to prevent duplicate requests within a time window.
/// Useful for preventing double-submit issues from the frontend.
/// Body hashing is capped at <see cref="MaxBodyHashBytes"/> to avoid reading
/// arbitrarily large payloads into memory. Multipart uploads are excluded entirely.
/// </summary>
public sealed class IdempotencyFilter : IAsyncActionFilter
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<IdempotencyFilter> _logger;
    private readonly TimeSpan _idempotencyWindow = TimeSpan.FromSeconds(5);

    /// <summary>64 KB cap: enough entropy for a unique hash, prevents DoS via large bodies.</summary>
    private const int MaxBodyHashBytes = 65_536;

    public IdempotencyFilter(
        IDistributedCache cache,
        ILogger<IdempotencyFilter> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        // Only check POST/PUT/DELETE requests
        if (context.HttpContext.Request.Method is not ("POST" or "PUT" or "DELETE"))
        {
            await next();
            return;
        }

        // Generate idempotency key from request
        var idempotencyKey = await GenerateIdempotencyKeyAsync(context.HttpContext);

        // Check if request already processed
        var cachedResult = await _cache.GetStringAsync(idempotencyKey);
        if (cachedResult != null)
        {
            _logger.LogWarning(
                "Duplicate request detected: {Method} {Path} from {IP}",
                context.HttpContext.Request.Method,
                context.HttpContext.Request.Path,
                context.HttpContext.Connection.RemoteIpAddress);

            var result = ResultExtensions.ToProblemDetails(
                DomainError.Conflict(
                    DomainErrorCodes.IdempotencyDuplicateRequest,
                    "This request was already processed. Please wait before retrying."));

            if (result.Value is ProblemDetails problemDetails)
            {
                problemDetails.Instance = context.HttpContext.Request.Path;
                problemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                problemDetails.Extensions["timestamp"] = DateTime.UtcNow;
            }

            context.Result = result;
            return;
        }

        // Mark request as in-progress
        await _cache.SetStringAsync(
            idempotencyKey,
            "processing",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _idempotencyWindow
            });

        // Execute action
        var executedContext = await next();

        // Update cache with result status
        if (executedContext.Result is OkObjectResult or CreatedResult or NoContentResult)
        {
            await _cache.SetStringAsync(
                idempotencyKey,
                "completed",
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = _idempotencyWindow
                });
        }
        else
        {
            // Remove from cache if failed, allow retry
            await _cache.RemoveAsync(idempotencyKey);
        }
    }

    private async Task<string> GenerateIdempotencyKeyAsync(HttpContext httpContext)
    {
        // Combine: Method + Path + UserId/IP + Body hash
        var request = httpContext.Request;
        var userId = httpContext.User?.Identity?.Name ?? "anonymous";
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Skip body hashing for multipart uploads (file content is not a useful key signal)
        string bodyHash = string.Empty;
        if (request.ContentLength > 0 &&
            !request.ContentType?.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase) == true)
        {
            request.EnableBuffering();

            // Read only the first MaxBodyHashBytes bytes — prevents reading 100 MB bodies into memory.
            var buffer = new byte[MaxBodyHashBytes];
            var bytesRead = await request.Body.ReadAsync(buffer.AsMemory(0, MaxBodyHashBytes));
            request.Body.Position = 0;

            bodyHash = Convert.ToBase64String(SHA256.HashData(buffer.AsSpan(0, bytesRead)));
        }

        var key = $"idempotency:{request.Method}:{request.Path}:{userId}:{ip}:{bodyHash}";
        return key;
    }
}

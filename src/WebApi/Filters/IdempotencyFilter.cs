using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Distributed;

namespace WebApi.Filters;

/// <summary>
/// Filter to prevent duplicate requests within a time window
/// Useful for preventing double-submit issues from frontend
/// </summary>
public sealed class IdempotencyFilter : IAsyncActionFilter
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<IdempotencyFilter> _logger;
    private readonly TimeSpan _idempotencyWindow = TimeSpan.FromSeconds(5);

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

            // Return 409 Conflict for duplicate request
            context.Result = new ConflictObjectResult(new
            {
                error = "DuplicateRequest",
                message = "This request was already processed. Please wait before retrying."
            });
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

        // Read and hash request body
        string bodyHash = "";
        if (request.ContentLength > 0)
        {
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;

            bodyHash = Convert.ToBase64String(
                SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        }

        var key = $"idempotency:{request.Method}:{request.Path}:{userId}:{ip}:{bodyHash}";
        return key;
    }
}

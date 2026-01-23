using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApi.Filters;

/// <summary>
/// Enforces request body size limits to prevent DoS attacks
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequestSizeLimitAttribute : Attribute, IAuthorizationFilter
{
    private readonly long _maxBytes;

    public RequestSizeLimitAttribute(long maxBytes)
    {
        _maxBytes = maxBytes;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var contentLength = context.HttpContext.Request.ContentLength;

        if (contentLength.HasValue && contentLength.Value > _maxBytes)
        {
            context.Result = new StatusCodeResult(StatusCodes.Status413PayloadTooLarge);
        }
    }
}

/// <summary>
/// Common request size limits
/// </summary>
public static class RequestSizeLimits
{
    /// <summary>1 MB - for JSON requests</summary>
    public const long OneM = 1_048_576;

    /// <summary>5 MB - for small files</summary>
    public const long FiveM = 5_242_880;

    /// <summary>10 MB - for medium files</summary>
    public const long TenM = 10_485_760;

    /// <summary>50 MB - for large files</summary>
    public const long FiftyM = 52_428_800;

    /// <summary>100 MB - for very large files</summary>
    public const long HundredM = 104_857_600;
}

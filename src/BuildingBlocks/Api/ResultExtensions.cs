using BuildingBlocks.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BuildingBlocks.Api;

/// <summary>
/// Extension methods to map <see cref="Result"/> / <see cref="Result{T}"/>
/// to <see cref="ProblemDetails"/>-compatible <see cref="IActionResult"/>.
/// All controllers should use these instead of returning anonymous error objects.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Convert a <see cref="Result"/> to an appropriate <see cref="IActionResult"/>.
    /// On success returns the provided success result; on failure returns a ProblemDetails response.
    /// </summary>
    public static IActionResult ToActionResult(this Result result, IActionResult successResult)
    {
        return result.IsSuccess
            ? successResult
            : ToProblemDetails(result.Error);
    }

    /// <summary>
    /// Convert a <see cref="Result{T}"/> to an appropriate <see cref="IActionResult"/>.
    /// On success invokes <paramref name="onSuccess"/>; on failure returns a ProblemDetails response.
    /// </summary>
    public static IActionResult ToActionResult<T>(
        this Result<T> result,
        Func<T, IActionResult> onSuccess)
    {
        return result.IsSuccess
            ? onSuccess(result.Value)
            : ToProblemDetails(result.Error);
    }

    /// <summary>
    /// Map a domain <see cref="Error"/> to a <see cref="ProblemDetails"/>-compatible
    /// <see cref="ObjectResult"/> with the correct HTTP status code.
    /// </summary>
    public static ObjectResult ToProblemDetails(Error error)
    {
        var statusCode = MapErrorTypeToStatusCode(error.Type);

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(error.Type),
            Detail = error.Message,
            Extensions =
            {
                ["errorCode"] = error.Code
            }
        };

        if (error.Metadata is not null)
        {
            foreach (var (key, value) in error.Metadata)
            {
                problemDetails.Extensions[key] = value;
            }
        }

        return new ObjectResult(problemDetails) { StatusCode = statusCode };
    }

    private static int MapErrorTypeToStatusCode(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Internal => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string GetTitle(ErrorType errorType) => errorType switch
    {
        ErrorType.Validation => "Bad Request",
        ErrorType.NotFound => "Not Found",
        ErrorType.Conflict => "Conflict",
        ErrorType.Unauthorized => "Unauthorized",
        ErrorType.Forbidden => "Forbidden",
        ErrorType.Internal => "Internal Server Error",
        _ => "An error occurred",
    };
}

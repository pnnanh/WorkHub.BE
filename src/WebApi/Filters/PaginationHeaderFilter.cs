using BuildingBlocks.Pagination;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApi.Filters;

/// <summary>
/// Adds pagination metadata to response headers when returning a PagedList
/// </summary>
public sealed class PaginationHeaderFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(
        ResultExecutingContext context,
        ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult { Value: not null } objectResult)
        {
            var valueType = objectResult.Value.GetType();

            if (valueType.IsGenericType &&
                valueType.GetGenericTypeDefinition() == typeof(PagedList<>))
            {
                var totalCount = valueType.GetProperty(nameof(PagedList<int>.TotalCount))?.GetValue(objectResult.Value);
                var pageNumber = valueType.GetProperty(nameof(PagedList<int>.PageNumber))?.GetValue(objectResult.Value);
                var pageSize = valueType.GetProperty(nameof(PagedList<int>.PageSize))?.GetValue(objectResult.Value);

                if (totalCount is int count && pageNumber is int page && pageSize is int size)
                {
                    context.HttpContext.Response.Headers["X-Total-Count"] = count.ToString();
                    context.HttpContext.Response.Headers["X-Page-Number"] = page.ToString();
                    context.HttpContext.Response.Headers["X-Page-Size"] = size.ToString();
                }
            }
        }

        await next();
    }
}

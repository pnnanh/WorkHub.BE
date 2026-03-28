using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Pagination;

/// <summary>
/// Extension methods for creating paged lists from IQueryable
/// </summary>
public static class PaginationExtensions
{
    public static IQueryable<T> ApplyPaging<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize)
    {
        var normalizedPageNumber = pageNumber < 1 ? 1 : pageNumber;
        var normalizedPageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        return query
            .Skip((normalizedPageNumber - 1) * normalizedPageSize)
            .Take(normalizedPageSize);
    }

    public static async Task<PagedList<T>> ToPagedListAsync<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .ApplyPaging(pageNumber, pageSize)
            .ToListAsync(cancellationToken);

        return PagedList<T>.Create(items, pageNumber, pageSize, totalCount);
    }

    public static PagedList<T> ToPagedList<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize)
    {
        var totalCount = query.Count();

        var items = query
            .ApplyPaging(pageNumber, pageSize)
            .ToList();

        return PagedList<T>.Create(items, pageNumber, pageSize, totalCount);
    }
}

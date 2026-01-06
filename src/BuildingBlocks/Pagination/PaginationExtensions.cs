using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Pagination;

/// <summary>
/// Extension methods for creating paged lists from IQueryable
/// </summary>
public static class PaginationExtensions
{
    public static async Task<PagedList<T>> ToPagedListAsync<T>(
        this IQueryable<T> query,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return PagedList<T>.Create(items, pageNumber, pageSize, totalCount);
    }
}

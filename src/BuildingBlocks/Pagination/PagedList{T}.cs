namespace BuildingBlocks.Pagination;

/// <summary>
/// Represents a paged list of items
/// </summary>
/// <typeparam name="T">The type of items in the list</typeparam>
public class PagedList<T>
{
    public List<T> Items { get; }
    public int PageNumber { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;

    public PagedList(List<T> items, int pageNumber, int pageSize, int totalCount)
    {
        Items = items;
        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public static PagedList<T> Create(List<T> items, int pageNumber, int pageSize, int totalCount)
    {
        return new PagedList<T>(items, pageNumber, pageSize, totalCount);
    }

    public static PagedList<T> Empty() => new(new List<T>(), 1, 20, 0);
}

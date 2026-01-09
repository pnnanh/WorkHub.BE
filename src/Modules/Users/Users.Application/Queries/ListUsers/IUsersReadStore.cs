using BuildingBlocks.Pagination;

namespace Users.Application.Queries.ListUsers;

public interface IUsersReadStore
{
    Task<PagedList<UserListItemDto>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? statusFilter,
        CancellationToken cancellationToken = default);
}

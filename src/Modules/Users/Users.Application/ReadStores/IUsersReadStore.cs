using BuildingBlocks.Pagination;
using Users.Application.Queries.ListUsers;

namespace Users.Application.ReadStores;

/// <summary>
/// Read store for user-related queries
/// </summary>
public interface IUsersReadStore
{
    Task<PagedList<UserListItemDto>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? statusFilter,
        CancellationToken cancellationToken = default);
}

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

    /// <summary>
    /// Get basic user information by user IDs (for cross-module queries)
    /// </summary>
    Task<Dictionary<Guid, string>> GetUserNamesByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default);
}


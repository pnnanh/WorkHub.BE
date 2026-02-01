using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using Users.Application.ReadStores;

namespace Users.Application.Queries.ListUsers;

internal sealed class ListUsersQueryHandler : IQueryHandler<ListUsersQuery, PagedList<UserListItemDto>>
{
    private readonly IUsersReadStore _readStore;

    public ListUsersQueryHandler(IUsersReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<PagedList<UserListItemDto>> Handle(ListUsersQuery query, CancellationToken ct)
    {
        return await _readStore.GetUsersAsync(
            query.PageNumber,
            query.PageSize,
            query.SearchTerm,
            query.StatusFilter,
            ct);
    }
}

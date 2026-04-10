using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Users.Application.ReadStores;

namespace Users.Application.Queries.SearchUsers;

public sealed class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, Result<SearchUsersResponse>>
{
    private readonly IUsersReadStore _readStore;

    public SearchUsersQueryHandler(IUsersReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<SearchUsersResponse>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        var page = await _readStore.GetUsersAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm,
            statusFilter: null,
            cancellationToken);

        var users = page.Items
            .Select(u => new UserSearchResultDto(
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                AvatarUrl: null,
                CurrentOrganizationId: request.OrganizationId))
            .ToList();

        return Result<SearchUsersResponse>.Success(
            new SearchUsersResponse(users, page.TotalCount, page.PageNumber, page.PageSize));
    }
}

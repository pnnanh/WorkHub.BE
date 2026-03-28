using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.SearchUsers;

public sealed class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, Result<SearchUsersResponse>>
{
    public Task<Result<SearchUsersResponse>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        // Placeholder: Would search users in database
        var response = new SearchUsersResponse(
            Users: new List<UserSearchResultDto>(),
            TotalCount: 0,
            PageNumber: request.PageNumber,
            PageSize: request.PageSize
        );

        return Task.FromResult(Result<SearchUsersResponse>.Success(response));
    }
}

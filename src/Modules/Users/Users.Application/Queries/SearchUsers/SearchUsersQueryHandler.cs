using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.SearchUsers;

public sealed class SearchUsersQueryHandler : IQueryHandler<SearchUsersQuery, Result<SearchUsersResponse>>
{
    public Task<Result<SearchUsersResponse>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<SearchUsersResponse>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "User search is not implemented yet")));
    }
}

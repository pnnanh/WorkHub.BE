using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.GetUserPreferences;

internal sealed class GetUserPreferencesQueryHandler : IQueryHandler<GetUserPreferencesQuery, Result<UserPreferencesDto>>
{
    public Task<Result<UserPreferencesDto>> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<UserPreferencesDto>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "User preference retrieval is not implemented yet")));
    }
}

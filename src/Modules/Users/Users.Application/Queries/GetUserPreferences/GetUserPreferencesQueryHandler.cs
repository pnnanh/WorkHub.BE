using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.GetUserPreferences;

internal sealed class GetUserPreferencesQueryHandler : IQueryHandler<GetUserPreferencesQuery, Result<UserPreferencesDto>>
{
    public Task<Result<UserPreferencesDto>> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        // Placeholder: Would fetch user preferences from database
        // For now, return default preferences
        var dto = new UserPreferencesDto(
            request.UserId,
            "light",
            "en",
            "UTC",
            true,
            "yyyy-MM-dd"
        );

        return Task.FromResult(Result<UserPreferencesDto>.Success(dto));
    }
}

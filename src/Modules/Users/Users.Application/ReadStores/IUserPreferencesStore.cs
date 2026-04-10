using Users.Application.Queries.GetUserPreferences;

namespace Users.Application.ReadStores;

public interface IUserPreferencesStore
{
    Task<UserPreferencesDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task SetAsync(UserPreferencesDto preferences, CancellationToken cancellationToken = default);
}

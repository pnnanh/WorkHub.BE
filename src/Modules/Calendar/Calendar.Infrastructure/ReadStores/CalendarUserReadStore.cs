using Calendar.Application.ReadStores;
using Users.Application.ReadStores;

namespace Calendar.Infrastructure.ReadStores;

public sealed class CalendarUserReadStore : ICalendarUserReadStore
{
    private readonly IUsersReadStore _usersReadStore;

    public CalendarUserReadStore(IUsersReadStore usersReadStore)
    {
        _usersReadStore = usersReadStore;
    }

    public Task<Dictionary<Guid, string>> GetUserNamesByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default)
        => _usersReadStore.GetUserNamesByIdsAsync(userIds, cancellationToken);
}

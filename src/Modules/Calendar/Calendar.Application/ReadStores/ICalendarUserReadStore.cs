namespace Calendar.Application.ReadStores;

public interface ICalendarUserReadStore
{
    Task<Dictionary<Guid, string>> GetUserNamesByIdsAsync(
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default);
}

using System.Collections.Concurrent;

namespace Infrastructure.Search;

/// <summary>
/// In-memory implementation of <see cref="ISearchIndexFailureStore"/>.
/// Suitable for development and testing. For production, replace with a persistent store.
/// </summary>
public sealed class InMemorySearchIndexFailureStore : ISearchIndexFailureStore
{
    private readonly ConcurrentDictionary<Guid, SearchIndexFailure> _failures = new();

    public Task RecordFailureAsync(
        SearchIndexFailure failure,
        CancellationToken cancellationToken = default)
    {
        _failures.AddOrUpdate(failure.Id, failure, (_, existing) =>
        {
            existing.AttemptCount++;
            existing.LastAttemptAtUtc = DateTime.UtcNow;
            existing.LastError = failure.LastError;
            return existing;
        });
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SearchIndexFailure>> GetPendingFailuresAsync(
        int batchSize = 100,
        CancellationToken cancellationToken = default)
    {
        var pending = _failures.Values
            .Where(f => !f.IsResolved)
            .OrderBy(f => f.FirstFailedAtUtc)
            .Take(batchSize)
            .ToList();

        return Task.FromResult<IReadOnlyList<SearchIndexFailure>>(pending);
    }

    public Task MarkResolvedAsync(
        Guid failureId,
        CancellationToken cancellationToken = default)
    {
        if (_failures.TryGetValue(failureId, out var failure))
            failure.IsResolved = true;

        return Task.CompletedTask;
    }
}

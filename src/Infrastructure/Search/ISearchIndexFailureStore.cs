namespace Infrastructure.Search;

/// <summary>
/// Stores indexing operations that failed during event-driven processing (L-14).
/// Consumers can replay failed entries to recover partial failures.
/// </summary>
public interface ISearchIndexFailureStore
{
    /// <summary>
    /// Records a failed indexing attempt so it can be replayed later.
    /// </summary>
    Task RecordFailureAsync(
        SearchIndexFailure failure,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns up to <paramref name="batchSize"/> failures that have not yet been successfully replayed.
    /// </summary>
    Task<IReadOnlyList<SearchIndexFailure>> GetPendingFailuresAsync(
        int batchSize = 100,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the given failure record as resolved so it is not returned again.
    /// </summary>
    Task MarkResolvedAsync(
        Guid failureId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents one recorded indexing failure.
/// </summary>
public sealed class SearchIndexFailure
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Alias of the index that was targeted.</summary>
    public string IndexAlias { get; init; } = string.Empty;

    /// <summary>The document ID that failed to index or delete.</summary>
    public string DocumentId { get; init; } = string.Empty;

    /// <summary>JSON-serialised document payload. Null for delete operations.</summary>
    public string? PayloadJson { get; init; }

    /// <summary>"index" or "delete".</summary>
    public string OperationType { get; init; } = "index";

    public int AttemptCount { get; set; }
    public DateTime FirstFailedAtUtc { get; init; } = DateTime.UtcNow;
    public DateTime LastAttemptAtUtc { get; set; } = DateTime.UtcNow;
    public string? LastError { get; set; }
    public bool IsResolved { get; set; }
}

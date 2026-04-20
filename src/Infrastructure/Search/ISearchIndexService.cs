namespace Infrastructure.Search;

/// <summary>
/// Manages Elasticsearch document indexing operations.
/// Supports event-driven indexing (L-3), alias versioning (L-13), and partial failure tracking (L-14).
/// </summary>
public interface ISearchIndexService
{
    /// <summary>
    /// Indexes a document. If a document with the same <paramref name="documentId"/> already exists,
    /// it is updated (upsert semantics). The actual index is resolved via the active alias.
    /// </summary>
    Task<bool> IndexDocumentAsync<T>(
        string indexAlias,
        string documentId,
        T document,
        CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Removes a document from the index identified by the active alias.
    /// </summary>
    Task<bool> DeleteDocumentAsync(
        string indexAlias,
        string documentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new versioned index (e.g. "tasks-v2"), runs the provided setup action,
    /// then atomically swings the alias to point at the new index (L-13).
    /// </summary>
    Task RebuildIndexWithAliasAsync<T>(
        string indexAlias,
        Func<string, Task> populateIndexAsync,
        CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Returns index health information for the given alias.
    /// </summary>
    Task<IndexHealthInfo> GetIndexHealthAsync(
        string indexAlias,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Diagnostic snapshot for an Elasticsearch index.
/// </summary>
public sealed record IndexHealthInfo(
    string Alias,
    string? CurrentIndexName,
    long DocumentCount,
    bool IsHealthy);

using System.Text.Json;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.IndexManagement;
using Elastic.Transport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Search;

/// <summary>
/// Elasticsearch implementation of <see cref="ISearchIndexService"/>.
/// Supports event-driven indexing (L-3), atomic alias swap for zero-downtime rebuilds (L-13),
/// and failure recording via <see cref="ISearchIndexFailureStore"/> (L-14).
/// </summary>
public sealed class ElasticSearchIndexService : ISearchIndexService
{
    private readonly ElasticsearchClient? _client;
    private readonly ElasticSearchOptions _options;
    private readonly ISearchIndexFailureStore _failureStore;
    private readonly ILogger<ElasticSearchIndexService> _logger;

    public ElasticSearchIndexService(
        IOptions<ElasticSearchOptions> options,
        ISearchIndexFailureStore failureStore,
        ILogger<ElasticSearchIndexService> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _failureStore = failureStore ?? throw new ArgumentNullException(nameof(failureStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (_options.Enabled && !string.IsNullOrWhiteSpace(_options.Uri))
        {
            var settings = new ElasticsearchClientSettings(new Uri(_options.Uri))
                .RequestTimeout(TimeSpan.FromSeconds(_options.RequestTimeoutSeconds));

            if (!string.IsNullOrWhiteSpace(_options.Username))
            {
                settings = settings.Authentication(
                    new BasicAuthentication(_options.Username, _options.Password ?? string.Empty));
            }

            _client = new ElasticsearchClient(settings);
        }
    }

    /// <inheritdoc />
    public async Task<bool> IndexDocumentAsync<T>(
        string indexAlias,
        string documentId,
        T document,
        CancellationToken cancellationToken = default) where T : class
    {
        if (_client is null)
        {
            _logger.LogWarning("Elasticsearch is disabled; skipping index of {DocumentId} in {Alias}", documentId, indexAlias);
            return false;
        }

        var resolvedIndex = ResolveIndexWithPrefix(indexAlias);

        var response = await _client.IndexAsync(
            document,
            idx => idx.Index(resolvedIndex).Id(documentId),
            cancellationToken);

        if (response.IsValidResponse)
            return true;

        _logger.LogWarning(
            "Failed to index document {DocumentId} in {Alias}: {Error}",
            documentId, indexAlias,
            response.ElasticsearchServerError?.Error?.Reason ?? "Unknown");

        // L-14: persist failure for later replay
        await _failureStore.RecordFailureAsync(new SearchIndexFailure
        {
            IndexAlias    = indexAlias,
            DocumentId    = documentId,
            PayloadJson   = JsonSerializer.Serialize(document),
            OperationType = "index",
            LastError     = response.ElasticsearchServerError?.Error?.Reason
        }, cancellationToken);

        return false;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteDocumentAsync(
        string indexAlias,
        string documentId,
        CancellationToken cancellationToken = default)
    {
        if (_client is null)
        {
            _logger.LogWarning("Elasticsearch is disabled; skipping delete of {DocumentId} in {Alias}", documentId, indexAlias);
            return false;
        }

        var resolvedIndex = ResolveIndexWithPrefix(indexAlias);
        var response = await _client.DeleteAsync(resolvedIndex, documentId, cancellationToken);

        if (response.IsValidResponse)
            return true;

        _logger.LogWarning(
            "Failed to delete document {DocumentId} from {Alias}: {Error}",
            documentId, indexAlias,
            response.ElasticsearchServerError?.Error?.Reason ?? "Unknown");

        // L-14: persist failure for later replay
        await _failureStore.RecordFailureAsync(new SearchIndexFailure
        {
            IndexAlias    = indexAlias,
            DocumentId    = documentId,
            OperationType = "delete",
            LastError     = response.ElasticsearchServerError?.Error?.Reason
        }, cancellationToken);

        return false;
    }

    /// <inheritdoc />
    /// <remarks>
    /// L-13 alias versioning: creates a new versioned index name (e.g. "tasks-v2"),
    /// calls the populate delegate, then atomically swaps the alias.
    /// </remarks>
    public async Task RebuildIndexWithAliasAsync<T>(
        string indexAlias,
        Func<string, Task> populateIndexAsync,
        CancellationToken cancellationToken = default) where T : class
    {
        if (_client is null)
        {
            _logger.LogWarning("Elasticsearch is disabled; skipping rebuild of alias {Alias}", indexAlias);
            return;
        }

        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var newIndexName = ResolveIndexWithPrefix($"{indexAlias}-{timestamp}");
        var aliasWithPrefix = ResolveIndexWithPrefix(indexAlias);

        _logger.LogInformation("Creating new index {NewIndex} for alias {Alias}", newIndexName, aliasWithPrefix);
        var createResp = await _client.Indices.CreateAsync(newIndexName, cancellationToken);
        if (!createResp.IsValidResponse)
        {
            _logger.LogError("Failed to create index {NewIndex}: {Error}",
                newIndexName, createResp.ElasticsearchServerError?.Error?.Reason);
            return;
        }

        try
        {
            await populateIndexAsync(newIndexName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Population of index {NewIndex} failed; rolling back", newIndexName);
            await _client.Indices.DeleteAsync(newIndexName, cancellationToken);
            return;
        }

        // Atomically swap alias: add new, remove all previous
        _logger.LogInformation("Swapping alias {Alias} → {NewIndex}", aliasWithPrefix, newIndexName);
        await _client.Indices.UpdateAliasesAsync(u => u
            .Actions(a => a
                .Remove(r => r.Index("*").Alias(aliasWithPrefix))
                .Add(add => add.Index(newIndexName).Alias(aliasWithPrefix))),
            cancellationToken);

        _logger.LogInformation("Alias {Alias} now points to {NewIndex}", aliasWithPrefix, newIndexName);
    }

    /// <inheritdoc />
    public async Task<IndexHealthInfo> GetIndexHealthAsync(
        string indexAlias,
        CancellationToken cancellationToken = default)
    {
        if (_client is null)
            return new IndexHealthInfo(indexAlias, null, 0, false);

        var resolvedAlias = ResolveIndexWithPrefix(indexAlias);

        var aliasResp = await _client.Indices.GetAliasAsync(
            new GetAliasRequest((Elastic.Clients.Elasticsearch.Names)resolvedAlias), cancellationToken);

        string? currentIndexName = null;
        if (aliasResp.IsValidResponse && aliasResp.Aliases is { Count: > 0 })
            currentIndexName = aliasResp.Aliases.Keys.First();

        var targetIndex = currentIndexName ?? resolvedAlias;
        var countResp = await _client.CountAsync<object>(c => c.Indices(targetIndex), cancellationToken);

        return new IndexHealthInfo(
            Alias: indexAlias,
            CurrentIndexName: currentIndexName,
            DocumentCount: countResp.IsValidResponse ? countResp.Count : 0,
            IsHealthy: countResp.IsValidResponse);
    }

    private string ResolveIndexWithPrefix(string indexAlias) =>
        string.IsNullOrWhiteSpace(_options.IndexPrefix)
            ? indexAlias
            : $"{_options.IndexPrefix}-{indexAlias}";
}

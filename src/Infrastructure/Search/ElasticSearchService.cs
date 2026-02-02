using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.QueryDsl;
using Elastic.Transport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Search;

/// <summary>
/// Elasticsearch implementation of search service
/// </summary>
public sealed class ElasticSearchService : ISearchService
{
    private readonly ElasticsearchClient? _client;
    private readonly ElasticSearchOptions _options;
    private readonly ILogger<ElasticSearchService> _logger;

    public ElasticSearchService(
        IOptions<ElasticSearchOptions> options,
        ILogger<ElasticSearchService> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        if (_options.Enabled && !string.IsNullOrWhiteSpace(_options.Uri))
        {
            var settings = new ElasticsearchClientSettings(new Uri(_options.Uri))
                .RequestTimeout(TimeSpan.FromSeconds(_options.RequestTimeoutSeconds));

            if (!string.IsNullOrWhiteSpace(_options.Username))
            {
                settings = settings.Authentication(new BasicAuthentication(_options.Username, _options.Password ?? string.Empty));
            }

            _client = new ElasticsearchClient(settings);
        }
    }

    public async Task<SearchResult<T>> SearchAsync<T>(
        SearchQuery query,
        CancellationToken cancellationToken = default) where T : class
    {
        if (_client == null)
        {
            _logger.LogWarning("Elasticsearch is not configured. Returning empty result.");
            return new SearchResult<T>
            {
                Items = new List<T>(),
                TotalCount = 0,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

        var indexName = GetIndexName<T>();
        var from = (query.Page - 1) * query.PageSize;

        Query searchQuery = string.IsNullOrWhiteSpace(query.SearchTerm)
            ? new MatchAllQuery()
            : new QueryStringQuery { Query = query.SearchTerm };

        var response = await _client.SearchAsync<T>(s => s
            .Indices(indexName)
            .From(from)
            .Size(query.PageSize)
            .Query(searchQuery),
            cancellationToken);

        if (!response.IsValidResponse)
        {
            _logger.LogWarning(
                "Elasticsearch search failed for index {Index}: {Error}",
                indexName,
                response.ElasticsearchServerError?.Error?.Reason ?? "Unknown error");

            return new SearchResult<T>
            {
                Items = new List<T>(),
                TotalCount = 0,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }

        var items = response.Documents.ToList();
        var total = response.Total > 0 ? (int)response.Total : items.Count;

        return new SearchResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    private string GetIndexName<T>() where T : class
    {
        var typeName = typeof(T).Name.ToLowerInvariant();
        return string.IsNullOrWhiteSpace(_options.IndexPrefix)
            ? typeName
            : $"{_options.IndexPrefix}-{typeName}";
    }
}

namespace Infrastructure.Search;

/// <summary>
/// Configuration options for Elasticsearch integration
/// </summary>
public sealed class ElasticSearchOptions
{
    public const string SectionName = "Elasticsearch";

    /// <summary>
    /// Enable Elasticsearch search service
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Elasticsearch URI (e.g., http://localhost:9200)
    /// </summary>
    public string? Uri { get; set; }

    /// <summary>
    /// Optional username for basic authentication
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Optional password for basic authentication
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Optional index prefix for multi-tenant setups
    /// </summary>
    public string IndexPrefix { get; set; } = "workhub";

    /// <summary>
    /// Default index name when type-specific index is not found
    /// </summary>
    public string DefaultIndex { get; set; } = "workhub-default";

    /// <summary>
    /// Request timeout in seconds
    /// </summary>
    public int RequestTimeoutSeconds { get; set; } = 30;
}

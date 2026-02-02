namespace Infrastructure.Persistence;

/// <summary>
/// Configuration options for database read replicas
/// </summary>
public sealed class ReadReplicaOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// Primary connection string (for writes)
    /// </summary>
    public string? PrimaryConnection { get; set; }

    /// <summary>
    /// Read replica connection string (for reads)
    /// </summary>
    public string? ReadReplicaConnection { get; set; }

    /// <summary>
    /// Enable read replica usage
    /// </summary>
    public bool EnableReadReplica { get; set; } = false;

    /// <summary>
    /// Percentage of reads to route to replica (0-100)
    /// Used for gradual rollout
    /// </summary>
    public int ReadReplicaPercentage { get; set; } = 100;

    /// <summary>
    /// Maximum replication lag in seconds to tolerate
    /// If lag exceeds this, reads fall back to primary
    /// </summary>
    public int MaxReplicationLagSeconds { get; set; } = 5;

    /// <summary>
    /// Additional read replicas for load balancing
    /// </summary>
    public List<string> AdditionalReadReplicas { get; set; } = new();
}

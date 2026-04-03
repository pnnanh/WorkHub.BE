using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BuildingBlocks.Results;

namespace Infrastructure.Persistence;

/// <summary>
/// Service for routing database operations between primary and read replicas
/// </summary>
public interface IConnectionRouter
{
    /// <summary>
    /// Get the connection string for read operations
    /// </summary>
    string GetReadConnectionString();

    /// <summary>
    /// Get the connection string for write operations
    /// </summary>
    string GetWriteConnectionString();

    /// <summary>
    /// Check if read replica is available and healthy
    /// </summary>
    bool IsReadReplicaAvailable();
}

/// <summary>
/// Default implementation of connection router with load balancing support
/// </summary>
public sealed class ConnectionRouter : IConnectionRouter
{
    private readonly ReadReplicaOptions _options;
    private readonly ILogger<ConnectionRouter> _logger;
    private readonly Random _random = new();
    private readonly List<string> _readConnections;
    private int _currentReplicaIndex;

    public ConnectionRouter(
        IOptions<ReadReplicaOptions> options,
        ILogger<ConnectionRouter> logger)
    {
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Build list of read connections
        _readConnections = new List<string>();

        if (!string.IsNullOrEmpty(_options.ReadReplicaConnection))
        {
            _readConnections.Add(_options.ReadReplicaConnection);
        }

        if (_options.AdditionalReadReplicas?.Count > 0)
        {
            _readConnections.AddRange(_options.AdditionalReadReplicas);
        }

        _logger.LogInformation(
            "Connection router initialized with {ReplicaCount} read replicas",
            _readConnections.Count);
    }

    public string GetReadConnectionString()
    {
        // If read replicas are disabled or not configured, use primary
        if (!_options.EnableReadReplica || _readConnections.Count == 0)
        {
            return GetWriteConnectionString();
        }

        // Check percentage-based routing
        if (_options.ReadReplicaPercentage < 100)
        {
            var roll = _random.Next(100);
            if (roll >= _options.ReadReplicaPercentage)
            {
                _logger.LogDebug("Routing read to primary based on percentage ({Roll}%)", roll);
                return GetWriteConnectionString();
            }
        }

        // Round-robin load balancing across replicas
        var connectionString = GetNextReplicaConnection();

        _logger.LogDebug("Routing read to replica");
        return connectionString;
    }

    public string GetWriteConnectionString()
    {
        if (string.IsNullOrEmpty(_options.PrimaryConnection))
        {
            throw new InvalidOperationException(ErrorCodes.PersistencePrimaryConnectionMissing);
        }

        return _options.PrimaryConnection;
    }

    public bool IsReadReplicaAvailable()
    {
        return _options.EnableReadReplica && _readConnections.Count > 0;
    }

    private string GetNextReplicaConnection()
    {
        if (_readConnections.Count == 1)
        {
            return _readConnections[0];
        }

        // Thread-safe round-robin
        var index = Interlocked.Increment(ref _currentReplicaIndex) % _readConnections.Count;
        return _readConnections[index];
    }
}

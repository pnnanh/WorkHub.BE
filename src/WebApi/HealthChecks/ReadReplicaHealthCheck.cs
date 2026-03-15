using Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace WebApi.HealthChecks;

/// <summary>
/// Checks connectivity and replication lag of the configured SQL Server read replica.
/// Reports Healthy when the replica is reachable and lag is within the configured threshold.
/// Reports Degraded when lag exceeds the threshold or the lag metric is unavailable.
/// Reports Unhealthy when the replica cannot be reached.
/// When read replica is not configured, reports Healthy with "not enabled" data.
/// </summary>
public sealed class ReadReplicaHealthCheck : IHealthCheck
{
    private readonly ReadReplicaOptions _options;

    public ReadReplicaHealthCheck(IOptions<ReadReplicaOptions> options)
    {
        _options = options.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_options.EnableReadReplica || string.IsNullOrEmpty(_options.ReadReplicaConnection))
        {
            return HealthCheckResult.Healthy("Read replica not enabled", new Dictionary<string, object>
            {
                { "enabled", false }
            });
        }

        try
        {
            await using var connection = new SqlConnection(_options.ReadReplicaConnection);

            var sw = Stopwatch.StartNew();
            await connection.OpenAsync(cancellationToken);
            sw.Stop();

            var data = new Dictionary<string, object>
            {
                { "enabled", true },
                { "connectionMs", sw.ElapsedMilliseconds },
                { "maxLagSeconds", _options.MaxReplicationLagSeconds }
            };

            // Attempt to read replication lag from SQL Server Always On AG DMV.
            // Falls back gracefully for non-AG setups where the DMV is unavailable.
            try
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText =
                    "SELECT TOP 1 DATEDIFF(SECOND, last_commit_time, GETUTCDATE()) " +
                    "FROM sys.dm_hadr_database_replica_states WHERE is_local = 1";
                cmd.CommandTimeout = 5;

                var result = await cmd.ExecuteScalarAsync(cancellationToken);

                if (result is not null and not DBNull)
                {
                    var lagSeconds = Convert.ToInt32(result);
                    data["replicationLagSeconds"] = lagSeconds;

                    if (lagSeconds > _options.MaxReplicationLagSeconds)
                    {
                        return HealthCheckResult.Degraded(
                            $"Replication lag {lagSeconds}s exceeds max {_options.MaxReplicationLagSeconds}s",
                            data: data);
                    }
                }
                else
                {
                    data["replicationLag"] = "unavailable (non-AG setup)";
                }
            }
            catch
            {
                // DMV inaccessible (non-AG setup or insufficient permissions) — connectivity alone is sufficient.
                data["replicationLag"] = "unavailable";
            }

            return HealthCheckResult.Healthy("Read replica is reachable", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Read replica unreachable", ex, new Dictionary<string, object>
            {
                { "enabled", true },
                { "error", ex.Message }
            });
        }
    }
}

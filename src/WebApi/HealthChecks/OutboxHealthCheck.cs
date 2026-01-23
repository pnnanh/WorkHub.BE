using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace WebApi.HealthChecks;

/// <summary>
/// Health check for Outbox processing
/// Verifies that outbox messages are being processed in a timely manner
/// </summary>
public sealed class OutboxHealthCheck : IHealthCheck
{
    private readonly IDbContextFactory<OutboxDbContext> _dbContextFactory;
    private const int UnprocessedMessageThreshold = 100;
    private const int OldestMessageThresholdMinutes = 10;

    public OutboxHealthCheck(IDbContextFactory<OutboxDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

            // Check 1: Count of unprocessed messages
            var unprocessedCount = await dbContext.Set<OutboxMessage>()
                .CountAsync(x => x.ProcessedOnUtc == null, cancellationToken);

            if (unprocessedCount > UnprocessedMessageThreshold)
            {
                return HealthCheckResult.Degraded(
                    $"High number of unprocessed outbox messages: {unprocessedCount}",
                    data: new Dictionary<string, object>
                    {
                        ["UnprocessedCount"] = unprocessedCount,
                        ["Threshold"] = UnprocessedMessageThreshold
                    });
            }

            // Check 2: Age of oldest unprocessed message
            var oldestMessage = await dbContext.Set<OutboxMessage>()
                .Where(x => x.ProcessedOnUtc == null)
                .OrderBy(x => x.CreatedOnUtc)
                .Select(x => x.CreatedOnUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (oldestMessage != default)
            {
                var age = DateTime.UtcNow - oldestMessage;
                if (age.TotalMinutes > OldestMessageThresholdMinutes)
                {
                    return HealthCheckResult.Degraded(
                        $"Oldest unprocessed message is {age.TotalMinutes:F1} minutes old",
                        data: new Dictionary<string, object>
                        {
                            ["OldestMessageAge"] = age,
                            ["Threshold"] = TimeSpan.FromMinutes(OldestMessageThresholdMinutes)
                        });
                }
            }

            return HealthCheckResult.Healthy(
                "Outbox processing is healthy",
                data: new Dictionary<string, object>
                {
                    ["UnprocessedCount"] = unprocessedCount,
                    ["CheckedAt"] = DateTime.UtcNow
                });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Failed to check outbox health",
                exception: ex);
        }
    }
}

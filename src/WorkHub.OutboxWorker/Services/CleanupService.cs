using AuditLog.Domain.Aggregates;
using AuditLog.Infrastructure.EF;
using BuildingBlocks.Idempotency;
using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WorkHub.OutboxWorker.Services;

public sealed class CleanupService : ICleanupService
{
    private readonly OutboxDbContext _outboxContext;
    private readonly AuditLogDbContext _auditLogContext;
    private readonly ILogger<CleanupService> _logger;
    private readonly DataRetentionOptions _retention;

    public CleanupService(
        OutboxDbContext outboxContext,
        AuditLogDbContext auditLogContext,
        IOptions<DataRetentionOptions> retentionOptions,
        ILogger<CleanupService> logger)
    {
        _outboxContext = outboxContext;
        _auditLogContext = auditLogContext;
        _logger = logger;
        _retention = retentionOptions.Value;
    }

    public async Task CleanupOldNotificationsAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_retention.NotificationRetentionDays);
        _logger.LogInformation("Cleaning soft-deleted notifications older than {CutoffDate}", cutoffDate);

        try
        {
            var deleted = await _outboxContext.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM notifications.Notifications WHERE IsDeleted = 1 AND DeletedAt < {cutoffDate}",
                cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation("Permanently removed {Count} soft-deleted notifications older than {CutoffDate}",
                    deleted, cutoffDate);
            }
            else
            {
                _logger.LogDebug("No soft-deleted notifications to clean up");
            }

            // Also clean expired notifications
            var now = DateTime.UtcNow;
            var expiredDeleted = await _outboxContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE notifications.Notifications SET IsDeleted = 1, DeletedAt = {now} WHERE IsDeleted = 0 AND ExpiresAt < {now}",
                cancellationToken);

            if (expiredDeleted > 0)
            {
                _logger.LogInformation("Soft-deleted {Count} expired notifications", expiredDeleted);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up notifications");
            throw;
        }
    }

    public async Task CleanupSoftDeletedFilesAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_retention.FileRetentionDays);
        _logger.LogInformation("Cleaning soft-deleted files older than {CutoffDate}", cutoffDate);

        try
        {
            // Permanently remove file metadata records that were soft-deleted beyond the retention window.
            // Physical file removal from blob storage is handled separately by IFileStorageService when
            // SoftDelete() is called; here we only clean the metadata rows.
            var deleted = await _outboxContext.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM filestorage.FileMetadata WHERE IsDeleted = 1 AND DeletedAt < {cutoffDate}",
                cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation(
                    "Permanently removed {Count} soft-deleted file metadata records older than {CutoffDate}",
                    deleted, cutoffDate);
            }
            else
            {
                _logger.LogDebug("No soft-deleted file metadata records to clean up");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up soft-deleted file metadata");
            throw;
        }
    }

    public async Task CleanupExpiredTokensAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var tokenCutoff = now.AddDays(-_retention.TokenRetentionDays);
        _logger.LogInformation("Cleaning expired/revoked refresh tokens older than {CutoffDate}", tokenCutoff);

        try
        {
            // Remove refresh tokens that have expired AND are past the retention window.
            // Tokens that are simply expired but within the window are kept for audit purposes.
            var deleted = await _outboxContext.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM auth.RefreshTokens WHERE ExpiresAt < {tokenCutoff}",
                cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation(
                    "Cleaned {Count} expired refresh tokens older than {CutoffDate}",
                    deleted, tokenCutoff);
            }
            else
            {
                _logger.LogDebug("No expired refresh tokens to clean up");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired refresh tokens");
            throw;
        }
    }

    public async Task CleanupProcessedOutboxMessagesAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_retention.OutboxRetentionDays);

        try
        {
            var deleted = await _outboxContext.Set<OutboxMessage>()
                .Where(x => x.ProcessedOnUtc != null && x.ProcessedOnUtc < cutoffDate)
                .ExecuteDeleteAsync(cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation("Cleaned {Count} processed outbox messages older than {CutoffDate}",
                    deleted, cutoffDate);
            }
            else
            {
                _logger.LogDebug("No old outbox messages to clean up");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up outbox messages");
            throw;
        }
    }

    public async Task CleanupOldAuditLogsAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_retention.AuditLogRetentionDays);
        _logger.LogInformation("Cleaning audit logs older than {CutoffDate}", cutoffDate);

        try
        {
            var deleted = await _auditLogContext.Set<AuditLogEntry>()
                .Where(x => x.Timestamp < cutoffDate)
                .ExecuteDeleteAsync(cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation("Cleaned {Count} audit log entries older than {CutoffDate}",
                    deleted, cutoffDate);
            }
            else
            {
                _logger.LogDebug("No old audit log entries to clean up");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up audit logs");
            throw;
        }
    }

    public async Task CleanupOldIdempotencyRecordsAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_retention.IdempotencyRetentionDays);
        _logger.LogInformation("Cleaning idempotency records older than {CutoffDate}", cutoffDate);

        try
        {
            var deleted = await _outboxContext.Set<ProcessedMessage>()
                .Where(x => x.ProcessedAt < cutoffDate)
                .ExecuteDeleteAsync(cancellationToken);

            if (deleted > 0)
            {
                _logger.LogInformation(
                    "Cleaned {Count} old idempotency records older than {CutoffDate}",
                    deleted, cutoffDate);
            }
            else
            {
                _logger.LogDebug("No old idempotency records to clean up");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up idempotency records");
            throw;
        }
    }
}


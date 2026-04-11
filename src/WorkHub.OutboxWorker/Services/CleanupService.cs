using BuildingBlocks.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace WorkHub.OutboxWorker.Services;

public sealed class CleanupService : ICleanupService
{
    private readonly OutboxDbContext _outboxContext;
    private readonly ILogger<CleanupService> _logger;

    private const int NotificationRetentionDays = 30;
    private const int FileRetentionDays = 7;
    private const int OutboxRetentionDays = 7;

    public CleanupService(
        OutboxDbContext outboxContext,
        ILogger<CleanupService> logger)
    {
        _outboxContext = outboxContext;
        _logger = logger;
    }

    public async Task CleanupOldNotificationsAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-NotificationRetentionDays);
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
        var cutoffDate = DateTime.UtcNow.AddDays(-FileRetentionDays);
        _logger.LogInformation("Cleaning soft-deleted files older than {CutoffDate}", cutoffDate);

        try
        {
            // Implementation requires:
            // 1. Access to FileStorage module DbContext
            // 2. Access to blob storage service (Azure/AWS)
            // Inject FileStorageDbContext and IFileStorageService when ready
            _logger.LogDebug("File cleanup queued - awaiting module integration");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up files");
            throw;
        }

        await Task.CompletedTask;
    }

    public async Task CleanupExpiredTokensAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        _logger.LogInformation("Cleaning expired refresh tokens at {Time}", now);

        try
        {
            // Implementation requires access to Auth module DbContext
            // Inject AuthDbContext when cross-module access is configured
            _logger.LogDebug("Token cleanup queued - awaiting module integration");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up tokens");
            throw;
        }

        await Task.CompletedTask;
    }

    public async Task CleanupProcessedOutboxMessagesAsync(CancellationToken cancellationToken)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-OutboxRetentionDays);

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
}


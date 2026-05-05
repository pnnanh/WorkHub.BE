namespace WorkHub.OutboxWorker.Services;

public interface ICleanupService
{
    Task CleanupOldNotificationsAsync(CancellationToken cancellationToken);
    Task CleanupSoftDeletedFilesAsync(CancellationToken cancellationToken);
    Task CleanupExpiredTokensAsync(CancellationToken cancellationToken);
    Task CleanupProcessedOutboxMessagesAsync(CancellationToken cancellationToken);
    Task CleanupOldAuditLogsAsync(CancellationToken cancellationToken);
    Task CleanupOldIdempotencyRecordsAsync(CancellationToken cancellationToken);
}

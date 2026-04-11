using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles FileUploadedDomainEvent and notifies user when upload completes
/// OPTIONAL: Only enable if you want file upload confirmations
/// </summary>
public class FileUploadedNotificationHandler : IdempotentDomainEventHandler<FileUploadedIntegrationEvent>
{
    private readonly INotificationRepository _repository;

    public FileUploadedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<FileUploadedNotificationHandler> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override async Task<string> HandleCoreAsync(FileUploadedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        if (notification.Size <= 10 * 1024 * 1024)
        {
            Logger.LogInformation(
                "Processed FileUploaded event for file {FileMetadataId} without notification",
                notification.FileMetadataId);
            return $"FileMetadataId: {notification.FileMetadataId}, NotificationSkipped: true";
        }

        var notificationResult = Notification.Create(
            userId: notification.UploadedBy,
            type: NotificationType.FileUploaded,
            title: "File Upload Complete",
            message: $"Your file '{notification.OriginalFileName}' has been uploaded successfully",
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            data: null,
            relatedEntityType: "File",
            relatedEntityId: notification.FileMetadataId,
            expiresAt: DateTime.UtcNow.AddDays(7));

        if (notificationResult.IsSuccess)
        {
            await _repository.AddAsync(notificationResult.Value, cancellationToken);
            Logger.LogInformation(
                "Processed FileUploaded event for file {FileMetadataId}",
                notification.FileMetadataId);
            return $"NotificationId: {notificationResult.Value.Id.Value}";
        }

        Logger.LogWarning("Skipped file uploaded notification for file {FileMetadataId}", notification.FileMetadataId);
        return $"FileMetadataId: {notification.FileMetadataId}, NotificationSkipped: true";
    }
}

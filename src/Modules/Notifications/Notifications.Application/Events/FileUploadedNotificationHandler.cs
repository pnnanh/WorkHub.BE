using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Domain.Enums;

namespace Notifications.Application.Events;

/// <summary>
/// Handles FileUploadedDomainEvent and notifies user when upload completes
/// OPTIONAL: Only enable if you want file upload confirmations
/// </summary>
public class FileUploadedNotificationHandler : INotificationHandler<FileUploadedIntegrationEvent>
{
    private readonly INotificationRepository _repository;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<FileUploadedNotificationHandler> _logger;

    public FileUploadedNotificationHandler(
        INotificationRepository repository,
        IIdempotencyStore idempotency,
        ILogger<FileUploadedNotificationHandler> logger)
    {
        _repository = repository;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task Handle(FileUploadedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(FileUploadedNotificationHandler);

        try
        {
            if (await _idempotency.HasProcessedAsync(messageId, handlerType, cancellationToken))
            {
                _logger.LogInformation("Duplicate FileUploaded event {MessageId}, skipping", messageId);
                return;
            }

            // Only notify for large files (> 10MB) to avoid notification spam
            if (notification.Size > 10 * 1024 * 1024)
            {
                var notificationResult = Notification.Create(
                    userId: notification.UploadedBy,
                    type: NotificationType.Success,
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
                }
            }

            await _idempotency.MarkAsProcessedAsync(
                messageId,
                handlerType,
                $"FileMetadataId: {notification.FileMetadataId}",
                cancellationToken);

            _logger.LogInformation(
                "Processed FileUploaded event for file {FileMetadataId}",
                notification.FileMetadataId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process FileUploaded event, MessageId {MessageId}",
                messageId);

            await _idempotency.MarkAsFailedAsync(messageId, handlerType, ex.Message, cancellationToken);
        }
    }
}

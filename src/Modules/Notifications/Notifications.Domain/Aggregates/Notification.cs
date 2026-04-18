using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using BuildingBlocks.Validation;
using Notifications.Domain.Events;
using SharedKernel.Domain.Enums;

namespace Notifications.Domain.Aggregates;

public sealed class Notification : AggregateRoot<NotificationId>
{
    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public NotificationPriority Priority { get; private set; }
    public string Title { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public string? Data { get; private set; }
    public string? RelatedEntityType { get; private set; }
    public Guid? RelatedEntityId { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAt { get; private set; }
    public new DateTime CreatedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }

    private Notification() { } // EF Core

    private Notification(
        NotificationId id,
        Guid userId,
        NotificationType type,
        NotificationPriority priority,
        string title,
        string message,
        string? data,
        string? relatedEntityType,
        Guid? relatedEntityId,
        DateTime utcNow,
        DateTime? expiresAt) : base(id)
    {
        UserId = userId;
        Type = type;
        Priority = priority;
        Title = title;
        Message = message;
        Data = data;
        RelatedEntityType = relatedEntityType;
        RelatedEntityId = relatedEntityId;
        IsRead = false;
        IsDeleted = false;
        CreatedAt = utcNow;
        ExpiresAt = expiresAt ?? utcNow.AddDays(30);
    }

    public static Result<Notification> Create(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        DateTime utcNow,
        string? data = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null,
        DateTime? expiresAt = null,
        NotificationPriority priority = NotificationPriority.Medium)
    {
        if (userId == Guid.Empty)
            return Result<Notification>.Failure(
                Error.Validation(ErrorCodes.NotificationInvalidUserId, "User ID is required"));

        if (string.IsNullOrWhiteSpace(title))
            return Result<Notification>.Failure(
                Error.Validation(ErrorCodes.NotificationTitleRequired, "Notification title is required"));

        if (title.Length > 200)
            return Result<Notification>.Failure(
                Error.Validation(ErrorCodes.NotificationTitleTooLong, "Title cannot exceed 200 characters"));

        if (string.IsNullOrWhiteSpace(message))
            return Result<Notification>.Failure(
                Error.Validation(ErrorCodes.NotificationMessageRequired, "Notification message is required"));

        if (message.Length > 1000)
            return Result<Notification>.Failure(
                Error.Validation(ErrorCodes.NotificationMessageTooLong, "Message cannot exceed 1000 characters"));

        var sanitizedTitle = TextSanitizer.SanitizePlainText(title);
        var sanitizedMessage = TextSanitizer.SanitizePlainText(message);

        var id = NotificationId.New();
        var notification = new Notification(
            id,
            userId,
            type,
            priority,
            sanitizedTitle,
            sanitizedMessage,
            data,
            relatedEntityType,
            relatedEntityId,
            utcNow,
            expiresAt);

        notification.RaiseDomainEvent(new NotificationCreatedDomainEvent(
            id.Value,
            userId,
            type,
            sanitizedTitle,
            sanitizedMessage,
            priority));

        return Result<Notification>.Success(notification);
    }

    public Result MarkAsRead(DateTime utcNow)
    {
        if (IsRead)
            return Result.Failure(
                Error.Validation(ErrorCodes.NotificationAlreadyRead, "Notification is already read"));

        IsRead = true;
        ReadAt = utcNow;

        RaiseDomainEvent(new NotificationReadDomainEvent(Id.Value, UserId));

        return Result.Success();
    }

    public Result SoftDelete(DateTime utcNow)
    {
        if (IsDeleted)
            return Result.Success();

        IsDeleted = true;
        DeletedAt = utcNow;

        RaiseDomainEvent(new NotificationDeletedDomainEvent(Id.Value, UserId));

        return Result.Success();
    }

    public bool IsExpired(DateTime utcNow)
    {
        return ExpiresAt.HasValue && utcNow > ExpiresAt.Value;
    }
}

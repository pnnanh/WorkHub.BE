using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace AuditLog.Domain.Aggregates;

public sealed class AuditLogEntry : Entity<AuditLogId>
{
    public Guid UserId { get; private set; }
    public string UserEmail { get; private set; } = null!;
    public AuditAction Action { get; private set; }
    public string EntityType { get; private set; } = null!;
    public Guid EntityId { get; private set; }
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public string? IpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime Timestamp { get; private set; }
    public string? AdditionalData { get; private set; }

    private AuditLogEntry() { } // EF Core

    private AuditLogEntry(
        AuditLogId id,
        Guid userId,
        string userEmail,
        AuditAction action,
        string entityType,
        Guid entityId,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        string? userAgent,
        string? additionalData,
        DateTime utcNow) : base(id)
    {
        UserId = userId;
        UserEmail = userEmail;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        OldValues = oldValues;
        NewValues = newValues;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        Timestamp = utcNow;
        AdditionalData = additionalData;
    }

    public static Result<AuditLogEntry> Create(
        Guid userId,
        string userEmail,
        AuditAction action,
        string entityType,
        Guid entityId,
        DateTime utcNow,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? additionalData = null)
    {
        if (userId == Guid.Empty)
            return Result<AuditLogEntry>.Failure(
                Error.Validation(ErrorCodes.AuditLogInvalidUserId, "User ID is required"));

        if (string.IsNullOrWhiteSpace(userEmail))
            return Result<AuditLogEntry>.Failure(
                Error.Validation(ErrorCodes.AuditLogUserEmailRequired, "User email is required"));

        if (string.IsNullOrWhiteSpace(entityType))
            return Result<AuditLogEntry>.Failure(
                Error.Validation(ErrorCodes.AuditLogEntityTypeRequired, "Entity type is required"));

        if (entityId == Guid.Empty)
            return Result<AuditLogEntry>.Failure(
                Error.Validation(ErrorCodes.AuditLogInvalidEntityId, "Entity ID is required"));

        var id = AuditLogId.New();
        var auditLog = new AuditLogEntry(
            id,
            userId,
            userEmail,
            action,
            entityType,
            entityId,
            oldValues,
            newValues,
            ipAddress,
            userAgent,
            additionalData,
            utcNow);

        return Result<AuditLogEntry>.Success(auditLog);
    }
}

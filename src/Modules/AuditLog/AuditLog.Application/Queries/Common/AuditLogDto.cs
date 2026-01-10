using SharedKernel.Domain.Enums;

namespace AuditLog.Application.Queries.Common;

public sealed record AuditLogDto(
    Guid Id,
    Guid UserId,
    string UserEmail,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    DateTime Timestamp,
    string? AdditionalData);

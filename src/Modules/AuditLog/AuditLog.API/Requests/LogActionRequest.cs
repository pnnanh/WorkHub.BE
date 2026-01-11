using System;
using SharedKernel.Domain.Enums;

namespace AuditLog.API.Requests;

public sealed record LogActionRequest(
    Guid UserId,
    string UserEmail,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    string? AdditionalData);

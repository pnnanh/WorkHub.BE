using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace AuditLog.Application.Commands.LogAction;

public sealed record LogActionCommand(
    Guid UserId,
    string UserEmail,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    string? AdditionalData) : ICommand<Result<Guid>>;

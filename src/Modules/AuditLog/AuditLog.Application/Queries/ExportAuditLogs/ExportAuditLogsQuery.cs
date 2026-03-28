using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace AuditLog.Application.Queries.ExportAuditLogs;

public sealed record ExportAuditLogsQuery(
    Guid? UserId,
    string? EntityType,
    Guid? EntityId,
    AuditAction? Action,
    DateTime? StartDate,
    DateTime? EndDate,
    string Format // "csv" or "json"
) : IQuery<Result<ExportAuditLogsResult>>;

public sealed record ExportAuditLogsResult(
    byte[] Data,
    string ContentType,
    string FileName
);

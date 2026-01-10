using AuditLog.Application.Queries.Common;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace AuditLog.Application.Queries.SearchAuditLogs;

public sealed record SearchAuditLogsQuery(
    Guid? UserId,
    string? EntityType,
    Guid? EntityId,
    AuditAction? Action,
    DateTime? StartDate,
    DateTime? EndDate,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

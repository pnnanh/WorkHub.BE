using AuditLog.Application.Queries.Common;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace AuditLog.Application.Queries.GetEntityAudit;

public sealed record GetEntityAuditQuery(
    string EntityType,
    Guid EntityId,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

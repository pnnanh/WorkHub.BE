using AuditLog.Application.DTOs;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace AuditLog.Application.Queries.GetEntityAudit;

public sealed record GetEntityAuditQuery(
    string EntityType,
    Guid EntityId,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

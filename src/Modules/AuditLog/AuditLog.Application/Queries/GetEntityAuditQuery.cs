using AuditLog.Application.DTOs;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace AuditLog.Application.Queries;

public sealed record GetEntityAuditQuery(
    string EntityType,
    Guid EntityId,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

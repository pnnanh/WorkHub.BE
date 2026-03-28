using AuditLog.Application.DTOs;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace AuditLog.Application.Queries.GetUserActivity;

public sealed record GetUserActivityQuery(
    Guid UserId,
    DateTime? StartDate,
    DateTime? EndDate,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

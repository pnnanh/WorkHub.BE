using AuditLog.Application.Queries.Common;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace AuditLog.Application.Queries.GetUserActivity;

public sealed record GetUserActivityQuery(
    Guid UserId,
    DateTime? StartDate,
    DateTime? EndDate,
    int PageSize,
    int PageNumber) : IQuery<Result<List<AuditLogDto>>>;

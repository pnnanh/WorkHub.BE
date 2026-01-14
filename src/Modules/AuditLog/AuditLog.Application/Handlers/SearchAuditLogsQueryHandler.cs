using AuditLog.Application.DTOs;
using AuditLog.Application.Queries;
using AuditLog.Domain.Repositories;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace AuditLog.Application.Handlers;

internal sealed class SearchAuditLogsQueryHandler
    : IQueryHandler<SearchAuditLogsQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public SearchAuditLogsQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        SearchAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var auditLogs = await _auditLogRepository.SearchAsync(
            request.UserId,
            request.EntityType,
            request.EntityId,
            request.Action,
            request.StartDate,
            request.EndDate,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        var dtos = auditLogs.Select(a => new AuditLogDto(
            a.Id.Value,
            a.UserId,
            a.UserEmail,
            a.Action,
            a.EntityType,
            a.EntityId,
            a.OldValues,
            a.NewValues,
            a.IpAddress,
            a.UserAgent,
            a.Timestamp,
            a.AdditionalData
        )).ToList();

        return Result<List<AuditLogDto>>.Success(dtos);
    }
}

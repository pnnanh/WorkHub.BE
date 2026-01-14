using AuditLog.Application.DTOs;
using AuditLog.Application.Queries;
using AuditLog.Domain.Repositories;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace AuditLog.Application.Handlers;

internal sealed class GetUserActivityQueryHandler
    : IQueryHandler<GetUserActivityQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public GetUserActivityQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        GetUserActivityQuery request,
        CancellationToken cancellationToken)
    {
        var auditLogs = await _auditLogRepository.GetByUserAsync(
            request.UserId,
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

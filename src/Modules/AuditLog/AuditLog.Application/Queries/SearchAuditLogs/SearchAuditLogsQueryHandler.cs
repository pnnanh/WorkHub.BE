using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace AuditLog.Application.Queries.SearchAuditLogs;

internal sealed class SearchAuditLogsQueryHandler
    : IQueryHandler<SearchAuditLogsQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogReadStore _readStore;

    public SearchAuditLogsQueryHandler(IAuditLogReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        SearchAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.SearchAsync(
            request.UserId,
            request.EntityType,
            request.EntityId,
            request.Action,
            request.StartDate,
            request.EndDate,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<AuditLogDto>>.Success(dtos);
    }
}

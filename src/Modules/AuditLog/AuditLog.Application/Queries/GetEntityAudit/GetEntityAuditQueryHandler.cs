using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace AuditLog.Application.Queries.GetEntityAudit;

internal sealed class GetEntityAuditQueryHandler
    : IQueryHandler<GetEntityAuditQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogReadStore _readStore;

    public GetEntityAuditQueryHandler(IAuditLogReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        GetEntityAuditQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.GetByEntityAsync(
            request.EntityType,
            request.EntityId,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<AuditLogDto>>.Success(dtos);
    }
}

using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace AuditLog.Application.Queries.GetUserActivity;

internal sealed class GetUserActivityQueryHandler
    : IQueryHandler<GetUserActivityQuery, Result<List<AuditLogDto>>>
{
    private readonly IAuditLogReadStore _readStore;

    public GetUserActivityQueryHandler(IAuditLogReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<AuditLogDto>>> Handle(
        GetUserActivityQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.GetByUserAsync(
            request.UserId,
            request.StartDate,
            request.EndDate,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        return Result<List<AuditLogDto>>.Success(dtos);
    }
}

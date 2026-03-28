using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Application.ReadStores;

namespace Organization.Application.Queries.GetOrganizationStatistics;

public sealed class GetOrganizationStatisticsQueryHandler : IQueryHandler<GetOrganizationStatisticsQuery, Result<OrganizationStatisticsDto>>
{
    private readonly IOrganizationReadStore _readStore;

    public GetOrganizationStatisticsQueryHandler(IOrganizationReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<OrganizationStatisticsDto>> Handle(GetOrganizationStatisticsQuery request, CancellationToken cancellationToken)
    {
        var statistics = await _readStore.GetOrganizationStatisticsAsync(request.OrganizationId, cancellationToken);
        return Result<OrganizationStatisticsDto>.Success(statistics);
    }
}

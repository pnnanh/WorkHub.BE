using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Organization.Application.Queries.ListOrganizations;
using Organization.Application.ReadStores;

namespace Organization.Application.Queries.GetOrganizationsByUserId;

internal sealed class GetOrganizationsByUserIdQueryHandler
    : IQueryHandler<GetOrganizationsByUserIdQuery, Result<PagedList<OrganizationListItemDto>>>
{
    private readonly IOrganizationReadStore _readStore;

    public GetOrganizationsByUserIdQueryHandler(IOrganizationReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<OrganizationListItemDto>>> Handle(
        GetOrganizationsByUserIdQuery request,
        CancellationToken cancellationToken)
    {
        var organizations = await _readStore.GetUserOrganizationsAsync(
            request.UserId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<OrganizationListItemDto>>.Success(organizations);
    }
}

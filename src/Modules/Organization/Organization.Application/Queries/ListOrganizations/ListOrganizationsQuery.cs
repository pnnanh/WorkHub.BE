using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Result;

namespace Organization.Application.Queries.ListOrganizations;

public sealed record ListOrganizationsQuery(
    int PageNumber = 1,
    int PageSize = 10) : IQuery<Result<PagedList<OrganizationListItemDto>>>;

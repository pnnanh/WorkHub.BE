using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Organization.Application.Queries.ListOrganizations;

namespace Organization.Application.Queries.GetOrganizationsByUserId;

public sealed record GetOrganizationsByUserIdQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<Result<PagedList<OrganizationListItemDto>>>;

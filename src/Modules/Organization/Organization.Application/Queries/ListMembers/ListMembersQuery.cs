using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;

namespace Organization.Application.Queries.ListMembers;

public sealed record ListMembersQuery(
    Guid OrganizationId,
    int PageNumber = 1,
    int PageSize = 10) : IQuery<Result<PagedList<OrganizationMemberDto>>>;

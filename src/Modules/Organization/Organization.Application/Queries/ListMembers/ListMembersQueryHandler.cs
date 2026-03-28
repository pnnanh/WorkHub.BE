using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Organization.Application.ReadStores;

namespace Organization.Application.Queries.ListMembers;

internal sealed class ListMembersQueryHandler 
    : IQueryHandler<ListMembersQuery, Result<PagedList<OrganizationMemberDto>>>
{
    private readonly IOrganizationReadStore _readStore;

    public ListMembersQueryHandler(IOrganizationReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<OrganizationMemberDto>>> Handle(
        ListMembersQuery request, 
        CancellationToken cancellationToken)
    {
        var members = await _readStore.GetMembersAsync(
            request.OrganizationId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<OrganizationMemberDto>>.Success(members);
    }
}

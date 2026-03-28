using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Teams.Application.ReadStores;

namespace Teams.Application.Queries.GetTeamMembers;

internal sealed class GetTeamMembersQueryHandler
    : IQueryHandler<GetTeamMembersQuery, Result<PagedList<TeamMemberDto>>>
{
    private readonly ITeamsReadStore _readStore;

    public GetTeamMembersQueryHandler(ITeamsReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<PagedList<TeamMemberDto>>> Handle(
        GetTeamMembersQuery request,
        CancellationToken cancellationToken)
    {
        var members = await _readStore.GetMembersAsync(
            request.TeamId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TeamMemberDto>>.Success(members);
    }
}

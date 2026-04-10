using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Services;
using Teams.Domain.Repositories;

namespace Teams.Application.Queries.SearchTeams;

internal sealed class SearchTeamsQueryHandler : IQueryHandler<SearchTeamsQuery, Result<SearchTeamsResult>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;

    public SearchTeamsQueryHandler(
        ITeamRepository teamRepository,
        ITeamMembershipLookupService teamMembershipLookupService)
    {
        _teamRepository = teamRepository;
        _teamMembershipLookupService = teamMembershipLookupService;
    }

    public async Task<Result<SearchTeamsResult>> Handle(SearchTeamsQuery request, CancellationToken cancellationToken)
    {
        var (teams, totalCount) = await _teamRepository.SearchAsync(
            request.OrganizationId,
            request.SearchTerm,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var uniqueLeadIds = teams.Select(t => t.LeadId).Distinct().ToList();
        var leadNameTasks = uniqueLeadIds.ToDictionary(
            id => id,
            id => _teamMembershipLookupService.GetUserDisplayNameAsync(id, cancellationToken));

        await Task.WhenAll(leadNameTasks.Values);

        var leadNames = leadNameTasks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Result);

        var teamDtos = teams.Select(t => new TeamSearchDto(
            t.Id.Value,
            t.Name.Value,
            t.Description,
            t.LeadId,
            leadNames.GetValueOrDefault(t.LeadId),
            t.Members.Count,
            t.CreatedAt
        )).ToList();

        return Result<SearchTeamsResult>.Success(new SearchTeamsResult(
            teamDtos,
            totalCount,
            request.PageNumber,
            request.PageSize
        ));
    }
}

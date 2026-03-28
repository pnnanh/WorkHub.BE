using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Teams.Application.Queries.SearchTeams;

internal sealed class SearchTeamsQueryHandler : IQueryHandler<SearchTeamsQuery, Result<SearchTeamsResult>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ICurrentUserService _currentUserService;

    public SearchTeamsQueryHandler(
        ITeamRepository teamRepository,
        ICurrentUserService currentUserService)
    {
        _teamRepository = teamRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<SearchTeamsResult>> Handle(SearchTeamsQuery request, CancellationToken cancellationToken)
    {
        var (teams, totalCount) = await _teamRepository.SearchAsync(
            request.OrganizationId,
            request.SearchTerm,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var teamDtos = teams.Select(t => new TeamSearchDto(
            t.Id.Value,
            t.Name.Value,
            t.Description,
            t.LeadId,
            null, // Would be populated via join with Users module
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

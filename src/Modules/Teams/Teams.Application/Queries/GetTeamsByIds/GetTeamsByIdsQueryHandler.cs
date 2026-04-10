using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Queries.GetTeamDetails;
using Teams.Application.Services;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Queries.GetTeamsByIds;

internal sealed class GetTeamsByIdsQueryHandler
    : IQueryHandler<GetTeamsByIdsQuery, Result<List<TeamDetailsDto>>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;

    public GetTeamsByIdsQueryHandler(
        ITeamRepository teamRepository,
        ITeamMembershipLookupService teamMembershipLookupService)
    {
        _teamRepository = teamRepository;
        _teamMembershipLookupService = teamMembershipLookupService;
    }

    public async Task<Result<List<TeamDetailsDto>>> Handle(
        GetTeamsByIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.TeamIds.Count == 0)
            return Result<List<TeamDetailsDto>>.Success(new List<TeamDetailsDto>());

        var ids = request.TeamIds.Select(id => TeamId.From(id)).ToList();
        var teams = await _teamRepository.GetByIdsAsync(ids, cancellationToken);

        var dtos = new List<TeamDetailsDto>(teams.Count);
        foreach (var team in teams)
        {
            var leadName = await _teamMembershipLookupService.GetUserDisplayNameAsync(
                team.LeadId,
                cancellationToken);

            dtos.Add(new TeamDetailsDto(
                team.Id.Value,
                team.OrganizationId,
                team.Name.Value,
                team.Description,
                team.LeadId,
                leadName ?? string.Empty,
                team.Status,
                team.Members.Count,
                team.CreatedAt,
                team.UpdatedAt));
        }

        return Result<List<TeamDetailsDto>>.Success(dtos);
    }
}

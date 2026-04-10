using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Services;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Queries.GetTeamDetails;

internal sealed class GetTeamDetailsQueryHandler
    : IQueryHandler<GetTeamDetailsQuery, Result<TeamDetailsDto>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;

    public GetTeamDetailsQueryHandler(
        ITeamRepository teamRepository,
        ITeamMembershipLookupService teamMembershipLookupService)
    {
        _teamRepository = teamRepository;
        _teamMembershipLookupService = teamMembershipLookupService;
    }

    public async Task<Result<TeamDetailsDto>> Handle(
        GetTeamDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
        {
            return Result<TeamDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));
        }

        var leadName = await _teamMembershipLookupService.GetUserDisplayNameAsync(
            team.LeadId,
            cancellationToken);

        var dto = new TeamDetailsDto(
            team.Id.Value,
            team.OrganizationId,
            team.Name.Value,
            team.Description,
            team.LeadId,
            leadName ?? string.Empty,
            team.Status,
            team.Members.Count,
            team.CreatedAt,
            team.UpdatedAt);

        return Result<TeamDetailsDto>.Success(dto);
    }
}

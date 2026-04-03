using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Queries.GetTeamDetails;

internal sealed class GetTeamDetailsQueryHandler
    : IQueryHandler<GetTeamDetailsQuery, Result<TeamDetailsDto>>
{
    private readonly ITeamRepository _teamRepository;

    public GetTeamDetailsQueryHandler(ITeamRepository teamRepository)
    {
        _teamRepository = teamRepository;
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

        var dto = new TeamDetailsDto(
            team.Id.Value,
            team.OrganizationId,
            team.Name.Value,
            team.Description,
            team.LeadId,
            "", // LeadName - will need to join with Users
            team.Status,
            team.Members.Count,
            team.CreatedAt,
            team.UpdatedAt);

        return Result<TeamDetailsDto>.Success(dto);
    }
}

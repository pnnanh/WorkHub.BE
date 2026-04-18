using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Services;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Teams.Application.Queries.GetTeamDetails;

internal sealed class GetTeamDetailsQueryHandler
    : IQueryHandler<GetTeamDetailsQuery, Result<TeamDetailsDto>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTeamDetailsQueryHandler(
        ITeamRepository teamRepository,
        ITeamMembershipLookupService teamMembershipLookupService,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _teamRepository = teamRepository;
        _teamMembershipLookupService = teamMembershipLookupService;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<TeamDetailsDto>> Handle(
        GetTeamDetailsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<TeamDetailsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
        {
            return Result<TeamDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));
        }

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(
                team.OrganizationId, currentUserId, cancellationToken))
        {
            return Result<TeamDetailsDto>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));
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

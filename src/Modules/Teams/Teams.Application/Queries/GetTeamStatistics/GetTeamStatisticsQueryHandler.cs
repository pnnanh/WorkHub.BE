using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Teams.Application.Queries.GetTeamStatistics;

public sealed class GetTeamStatisticsQueryHandler : IQueryHandler<GetTeamStatisticsQuery, Result<TeamStatisticsDto>>
{
    private readonly ITeamsReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamMembershipIntegrationService _teamMembershipService;

    public GetTeamStatisticsQueryHandler(
        ITeamsReadStore readStore,
        ICurrentUserService currentUserService,
        ITeamMembershipIntegrationService teamMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _teamMembershipService = teamMembershipService;
    }

    public async Task<Result<TeamStatisticsDto>> Handle(GetTeamStatisticsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<TeamStatisticsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _teamMembershipService.IsUserMemberOfTeamAsync(
                request.TeamId, currentUserId, cancellationToken))
        {
            return Result<TeamStatisticsDto>.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "You are not a member of this team"));
        }

        var statistics = await _readStore.GetTeamStatisticsAsync(request.TeamId, cancellationToken);
        return Result<TeamStatisticsDto>.Success(statistics);
    }
}

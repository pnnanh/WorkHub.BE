using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Teams.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Teams.Application.Queries.GetTeamMembers;

internal sealed class GetTeamMembersQueryHandler
    : IQueryHandler<GetTeamMembersQuery, Result<PagedList<TeamMemberDto>>>
{
    private readonly ITeamsReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamMembershipIntegrationService _teamMembershipService;

    public GetTeamMembersQueryHandler(
        ITeamsReadStore readStore,
        ICurrentUserService currentUserService,
        ITeamMembershipIntegrationService teamMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _teamMembershipService = teamMembershipService;
    }

    public async Task<Result<PagedList<TeamMemberDto>>> Handle(
        GetTeamMembersQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<PagedList<TeamMemberDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _teamMembershipService.IsUserMemberOfTeamAsync(
                request.TeamId, currentUserId, cancellationToken))
        {
            return Result<PagedList<TeamMemberDto>>.Failure(
                Error.Forbidden(ErrorCodes.TeamInsufficientPermissions, "You are not a member of this team"));
        }

        var members = await _readStore.GetMembersAsync(
            request.TeamId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<TeamMemberDto>>.Success(members);
    }
}

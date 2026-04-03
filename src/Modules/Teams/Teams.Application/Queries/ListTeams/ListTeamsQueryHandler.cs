using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Application.ReadStores;

namespace Teams.Application.Queries.ListTeams;

internal sealed class ListTeamsQueryHandler
    : IQueryHandler<ListTeamsQuery, Result<PagedList<TeamListItemDto>>>
{
    private readonly ITeamsReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public ListTeamsQueryHandler(
        ITeamsReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<PagedList<TeamListItemDto>>> Handle(
        ListTeamsQuery request,
        CancellationToken cancellationToken)
    {
        PagedList<TeamListItemDto> teams;

        if (request.OrganizationId.HasValue)
        {
            // Get teams for specific organization
            teams = await _readStore.GetTeamsAsync(
                request.OrganizationId,
                request.PageNumber,
                request.PageSize,
                cancellationToken);
        }
        else
        {
            // Get teams user is a member of
            if (_currentUserService.UserId is not { } currentUserId)
        return Result<PagedList<TeamListItemDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

            teams = await _readStore.GetUserTeamsAsync(
                currentUserId,
                request.PageNumber,
                request.PageSize,
                cancellationToken);
        }

        return Result<PagedList<TeamListItemDto>>.Success(teams);
    }
}

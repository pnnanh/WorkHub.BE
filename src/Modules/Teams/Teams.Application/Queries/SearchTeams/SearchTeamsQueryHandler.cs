using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Teams.Application.Services;
using Teams.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Teams.Application.Queries.SearchTeams;

internal sealed class SearchTeamsQueryHandler : IQueryHandler<SearchTeamsQuery, Result<SearchTeamsResult>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public SearchTeamsQueryHandler(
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

    public async Task<Result<SearchTeamsResult>> Handle(SearchTeamsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<SearchTeamsResult>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(
                request.OrganizationId, currentUserId, cancellationToken))
        {
            return Result<SearchTeamsResult>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));
        }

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

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Application.Services;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Commands.RemoveTeamMember;

internal sealed class RemoveTeamMemberCommandHandler : ICommandHandler<RemoveTeamMemberCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public RemoveTeamMemberCommandHandler(
        ITeamRepository teamRepository,
        ITeamMembershipLookupService teamMembershipLookupService,
        ICurrentUserService currentUserService,
        ITeamsUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _teamMembershipLookupService = teamMembershipLookupService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var isOrgAdmin = await _teamMembershipLookupService.IsUserOrgAdminOrOwnerAsync(
            team.OrganizationId,
            currentUserId,
            cancellationToken);

        var removeResult = team.RemoveMember(request.UserId, currentUserId, isOrgAdmin);
        if (removeResult.IsFailure)
            return removeResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

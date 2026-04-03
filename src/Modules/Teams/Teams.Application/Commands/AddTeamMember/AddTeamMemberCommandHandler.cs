using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Application.Services;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Commands.AddTeamMember;

internal sealed class AddTeamMemberCommandHandler : ICommandHandler<AddTeamMemberCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public AddTeamMemberCommandHandler(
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

    public async Task<Result> Handle(AddTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));

        var userExists = await _teamMembershipLookupService.UserExistsAsync(request.UserId, cancellationToken);
        if (!userExists)
            return Result.Failure(Error.NotFound(ErrorCodes.UserNotFound, "User not found"));

        var isOrganizationMember = await _teamMembershipLookupService.IsUserMemberOfOrganizationAsync(
            team.OrganizationId,
            request.UserId,
            cancellationToken);

        if (!isOrganizationMember)
            return Result.Failure(
                Error.Validation(ErrorCodes.TeamUserNotOrganizationMember,
                    "User must be a member of the organization"));

        if (_currentUserService.UserId is not { } currentUserId)
        return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var addResult = team.AddMember(request.UserId, currentUserId, DateTimeOffset.UtcNow.UtcDateTime);
        if (addResult.IsFailure)
            return addResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

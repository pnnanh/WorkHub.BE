using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Commands.UnarchiveTeam;

internal sealed class UnarchiveTeamCommandHandler : ICommandHandler<UnarchiveTeamCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public UnarchiveTeamCommandHandler(
        ITeamRepository teamRepository,
        ICurrentUserService currentUserService,
        ITeamsUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UnarchiveTeamCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));

        if (_currentUserService.UserId is not { } currentUserId)
        return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var unarchiveResult = team.Unarchive(currentUserId);
        if (unarchiveResult.IsFailure)
            return unarchiveResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

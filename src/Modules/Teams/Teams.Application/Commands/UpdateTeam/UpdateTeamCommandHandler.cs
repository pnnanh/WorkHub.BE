using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Commands.UpdateTeam;

internal sealed class UpdateTeamCommandHandler : ICommandHandler<UpdateTeamCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public UpdateTeamCommandHandler(
        ITeamRepository teamRepository,
        ITeamsUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateTeamCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound(ErrorCodes.TeamNotFound, "Team not found"));

        var updateResult = team.Update(request.Name, request.Description);
        if (updateResult.IsFailure)
            return updateResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

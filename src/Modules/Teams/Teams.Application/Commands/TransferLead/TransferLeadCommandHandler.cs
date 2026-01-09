using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Interfaces;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;

namespace Teams.Application.Commands.TransferLead;

internal sealed class TransferLeadCommandHandler : ICommandHandler<TransferLeadCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public TransferLeadCommandHandler(
        ITeamRepository teamRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(TransferLeadCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound("Team.NotFound", "Team not found"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var transferResult = team.TransferLead(request.NewLeadId, currentUserId);
        if (transferResult.IsFailure)
            return transferResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

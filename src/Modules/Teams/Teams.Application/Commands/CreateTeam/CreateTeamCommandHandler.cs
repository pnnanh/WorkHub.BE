using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Teams.Application.Services;
using Teams.Domain.Repositories;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Application.Commands.CreateTeam;

internal sealed class CreateTeamCommandHandler : ICommandHandler<CreateTeamCommand, Result<Guid>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly ITeamMembershipLookupService _teamMembershipLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITeamsUnitOfWork _unitOfWork;

    public CreateTeamCommandHandler(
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

    public async Task<Result<Guid>> Handle(
        CreateTeamCommand request,
        CancellationToken cancellationToken)
    {
        var organizationExists = await _teamMembershipLookupService.OrganizationExistsAsync(
            request.OrganizationId,
            cancellationToken);

        if (!organizationExists)
            return Result<Guid>.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        var exists = await _teamRepository.ExistsByNameAsync(
            request.OrganizationId,
            request.Name,
            cancellationToken);

        if (exists)
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.TeamNameAlreadyExists,
                    "A team with this name already exists in the organization"));

        if (_currentUserService.UserId is not { } currentUserId)
        return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var leadId = request.LeadId ?? currentUserId;

        var leadIsOrganizationMember = await _teamMembershipLookupService.IsUserMemberOfOrganizationAsync(
            request.OrganizationId,
            leadId,
            cancellationToken);

        if (!leadIsOrganizationMember)
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.TeamLeadNotOrganizationMember,
                    "Team lead must be a member of the organization"));

        var teamResult = TeamAggregate.Create(
            request.OrganizationId,
            request.Name,
            request.Description,
            leadId,
            DateTimeOffset.UtcNow.UtcDateTime);

        if (teamResult.IsFailure)
            return Result<Guid>.Failure(teamResult.Error);

        await _teamRepository.AddAsync(teamResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(teamResult.Value.Id.Value);
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;
using Teams.Domain.Repositories;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace Teams.Application.Commands.CreateTeam;

internal sealed class CreateTeamCommandHandler : ICommandHandler<CreateTeamCommand, Result<Guid>>
{
    private readonly ITeamRepository _teamRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTeamCommandHandler(
        ITeamRepository teamRepository,
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateTeamCommand request,
        CancellationToken cancellationToken)
    {
        // Check if organization exists
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result<Guid>.Failure(
                Error.NotFound("Organization.NotFound", "Organization not found"));

        // Check if team name already exists in organization
        var exists = await _teamRepository.ExistsByNameAsync(
            request.OrganizationId,
            request.Name,
            cancellationToken);

        if (exists)
            return Result<Guid>.Failure(
                Error.Validation("Team.NameAlreadyExists",
                    "A team with this name already exists in the organization"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        // Use specified lead or current user
        var leadId = request.LeadId ?? currentUserId;

        // Verify lead is a member of the organization
        if (!organization.Members.Any(m => m.UserId == leadId))
            return Result<Guid>.Failure(
                Error.Validation("Team.LeadNotOrganizationMember",
                    "Team lead must be a member of the organization"));

        // Create team
        var teamResult = TeamAggregate.Create(
            request.OrganizationId,
            request.Name,
            request.Description,
            leadId);

        if (teamResult.IsFailure)
            return Result<Guid>.Failure(teamResult.Error);

        await _teamRepository.AddAsync(teamResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(teamResult.Value.Id.Value);
    }
}

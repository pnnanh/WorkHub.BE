using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;
using Teams.Domain.Aggregates;
using Teams.Domain.Repositories;
using Users.Domain.Repositories;

namespace Teams.Application.Commands.AddTeamMember;

internal sealed class AddTeamMemberCommandHandler : ICommandHandler<AddTeamMemberCommand, Result>
{
    private readonly ITeamRepository _teamRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public AddTeamMemberCommandHandler(
        ITeamRepository teamRepository,
        IOrganizationRepository organizationRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddTeamMemberCommand request, CancellationToken cancellationToken)
    {
        var team = await _teamRepository.GetByIdAsync(
            TeamId.From(request.TeamId),
            cancellationToken);

        if (team is null)
            return Result.Failure(Error.NotFound("Team.NotFound", "Team not found"));

        // Check if user exists
        var user = await _userRepository.GetByIdAsync(
            new Users.Domain.Aggregates.UserId(request.UserId),
            cancellationToken);

        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found"));

        // Verify user is a member of the organization
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(team.OrganizationId),
            cancellationToken);

        if (organization is null || !organization.Members.Any(m => m.UserId == request.UserId))
            return Result.Failure(
                Error.Validation("Team.UserNotOrganizationMember",
                    "User must be a member of the organization"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var addResult = team.AddMember(request.UserId, currentUserId);
        if (addResult.IsFailure)
            return addResult;

        await _teamRepository.UpdateAsync(team, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

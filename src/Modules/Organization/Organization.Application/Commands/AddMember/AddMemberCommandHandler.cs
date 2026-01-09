using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;
using Users.Domain.Repositories;

namespace Organization.Application.Commands.AddMember;

internal sealed class AddMemberCommandHandler : ICommandHandler<AddMemberCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public AddMemberCommandHandler(
        IOrganizationRepository organizationRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddMemberCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound("Organization.NotFound", "Organization not found"));

        // Check if user exists
        var user = await _userRepository.GetByIdAsync(
            new Users.Domain.Aggregates.UserId(request.UserId), 
            cancellationToken);

        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found"));

        var currentUserId = _currentUserService.UserId 
            ?? throw new InvalidOperationException("User must be authenticated");

        var addResult = organization.AddMember(request.UserId, request.Role, currentUserId);
        if (addResult.IsFailure)
            return addResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

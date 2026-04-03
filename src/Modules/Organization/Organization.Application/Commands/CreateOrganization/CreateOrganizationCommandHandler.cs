using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;
using OrganizationAggregate = Organization.Domain.Aggregates.Organization;

namespace Organization.Application.Commands.CreateOrganization;

internal sealed class CreateOrganizationCommandHandler 
    : ICommandHandler<CreateOrganizationCommand, Result<Guid>>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public CreateOrganizationCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateOrganizationCommand request, 
        CancellationToken cancellationToken)
    {
        // Check if organization name already exists
        var exists = await _organizationRepository.ExistsByNameAsync(request.Name, cancellationToken);
        if (exists)
        {
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.OrganizationNameAlreadyExists, 
                    "An organization with this name already exists"));
        }

        if (_currentUserService.UserId is not { } currentUserId)
        return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Create organization
        var organizationResult = OrganizationAggregate.Create(
            request.Name,
            request.Description,
            request.Industry,
            request.LogoUrl,
            currentUserId,
            DateTimeOffset.UtcNow.UtcDateTime);

        if (organizationResult.IsFailure)
            return Result<Guid>.Failure(organizationResult.Error);

        await _organizationRepository.AddAsync(organizationResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(organizationResult.Value.Id.Value);
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Application.Services;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.AddMember;

internal sealed class AddMemberCommandHandler : ICommandHandler<AddMemberCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationUserLookupService _organizationUserLookupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public AddMemberCommandHandler(
        IOrganizationRepository organizationRepository,
        IOrganizationUserLookupService organizationUserLookupService,
        ICurrentUserService currentUserService,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _organizationUserLookupService = organizationUserLookupService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddMemberCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        var userExists = await _organizationUserLookupService.ExistsAsync(request.UserId, cancellationToken);
        if (!userExists)
            return Result.Failure(Error.NotFound(ErrorCodes.UserNotFound, "User not found"));

        var isActiveUser = await _organizationUserLookupService.IsActiveAsync(request.UserId, cancellationToken);
        if (!isActiveUser)
            return Result.Failure(Error.Validation(ErrorCodes.UserNotActive, "Only active users can be added to organization"));

        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var addResult = organization.AddMember(request.UserId, request.Role, currentUserId, DateTimeOffset.UtcNow.UtcDateTime);
        if (addResult.IsFailure)
            return addResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

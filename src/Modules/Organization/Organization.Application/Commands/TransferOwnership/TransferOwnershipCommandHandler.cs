using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;

namespace Organization.Application.Commands.TransferOwnership;

internal sealed class TransferOwnershipCommandHandler : ICommandHandler<TransferOwnershipCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public TransferOwnershipCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(TransferOwnershipCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        if (_currentUserService.UserId is not { } currentUserId)
        return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var result = organization.TransferOwnership(request.NewOwnerId, currentUserId);
        if (result.IsFailure)
            return result;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

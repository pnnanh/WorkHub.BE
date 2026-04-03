using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.RemoveMember;

internal sealed class RemoveMemberCommandHandler : ICommandHandler<RemoveMemberCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public RemoveMemberCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        if (_currentUserService.UserId is not { } currentUserId)
        return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var removeResult = organization.RemoveMember(request.UserId, currentUserId);
        if (removeResult.IsFailure)
            return removeResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

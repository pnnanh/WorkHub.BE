using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.CancelInvitation;

internal sealed class CancelInvitationCommandHandler : ICommandHandler<CancelInvitationCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public CancelInvitationCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(CancelInvitationCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound("Organization.NotFound", "Organization not found"));

        // Check if user has permission
        if (!organization.IsAdminOrOwner(currentUserId))
            return Result.Failure(Error.Forbidden("Organization.NotAuthorized", "User is not authorized to cancel invitations"));

        var cancelResult = organization.CancelInvitation(request.InvitationId);
        if (cancelResult.IsFailure)
            return cancelResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

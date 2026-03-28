using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.ResendInvitation;

internal sealed class ResendInvitationCommandHandler : ICommandHandler<ResendInvitationCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public ResendInvitationCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ResendInvitationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result.Failure(Error.Unauthorized("User.NotAuthenticated", "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound("Organization.NotFound", "Organization not found"));

        // Check if user has permission
        if (!organization.IsAdminOrOwner(currentUserId))
            return Result.Failure(Error.Forbidden("Organization.NotAuthorized", "User is not authorized to resend invitations"));

        var resendResult = organization.ResendInvitation(request.InvitationId);
        if (resendResult.IsFailure)
            return resendResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // In a real implementation, this would trigger sending an email
        return Result.Success();
    }
}

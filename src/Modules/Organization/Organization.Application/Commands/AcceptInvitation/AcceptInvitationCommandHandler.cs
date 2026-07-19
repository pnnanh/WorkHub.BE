using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.AcceptInvitation;

internal sealed class AcceptInvitationCommandHandler : ICommandHandler<AcceptInvitationCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIdentityIntegrationService _userIdentityService;

    public AcceptInvitationCommandHandler(
        IOrganizationRepository organizationRepository,
        IOrganizationUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IUserIdentityIntegrationService userIdentityService)
    {
        _organizationRepository = organizationRepository;
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _userIdentityService = userIdentityService;
    }

    public async Task<Result> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        // Verify the invitation belongs to the current user's email address
        var invitation = organization.Invitations.FirstOrDefault(i => i.Id == request.InvitationId);
        if (invitation is null)
            return Result.Failure(Error.NotFound(ErrorCodes.InvitationNotFound, "Invitation not found"));

        var userInfo = await _userIdentityService.GetByIdAsync(currentUserId, cancellationToken);
        if (userInfo is null)
            return Result.Failure(Error.NotFound(ErrorCodes.AuthUserNotFound, "User not found"));

        if (invitation.Email != userInfo.Email.Trim().ToLowerInvariant())
            return Result.Failure(Error.Forbidden(ErrorCodes.InvitationEmailMismatch, "This invitation was not sent to your email address"));

        var result = organization.AcceptInvitation(request.InvitationId);
        if (result.IsFailure)
            return result;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Organization.Application.Commands.ResendInvitation;

internal sealed class ResendInvitationCommandHandler : ICommandHandler<ResendInvitationCommand, Result>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrganizationUnitOfWork _unitOfWork;

    public ResendInvitationCommandHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IOrganizationUnitOfWork unitOfWork)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ResendInvitationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result.Failure(Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        if (!organization.IsAdminOrOwner(currentUserId))
            return Result.Failure(Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "User is not authorized to resend invitations"));

        var resendResult = organization.ResendInvitation(request.InvitationId, _dateTimeProvider.UtcNow);
        if (resendResult.IsFailure)
            return resendResult;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

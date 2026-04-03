using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Queries.GetPendingInvitations;

internal sealed class GetPendingInvitationsQueryHandler 
    : IQueryHandler<GetPendingInvitationsQuery, Result<PendingInvitationsResult>>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetPendingInvitationsQueryHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<PendingInvitationsResult>> Handle(
        GetPendingInvitationsQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<PendingInvitationsResult>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result<PendingInvitationsResult>.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));

        // Check if user has permission to view invitations
        if (!organization.IsAdminOrOwner(currentUserId))
            return Result<PendingInvitationsResult>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "User is not authorized to view invitations"));

        return Result<PendingInvitationsResult>.Failure(
            Error.Validation(
                ErrorCodes.FeatureNotImplemented,
                "Pending invitation listing is not implemented yet"));
    }
}

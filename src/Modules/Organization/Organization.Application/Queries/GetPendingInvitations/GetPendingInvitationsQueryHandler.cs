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
        return Result<PendingInvitationsResult>.Failure(Error.Unauthorized("User.NotAuthenticated", "User must be authenticated"));

        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId),
            cancellationToken);

        if (organization is null)
            return Result<PendingInvitationsResult>.Failure(
                Error.NotFound("Organization.NotFound", "Organization not found"));

        // Check if user has permission to view invitations
        if (!organization.IsAdminOrOwner(currentUserId))
            return Result<PendingInvitationsResult>.Failure(
                Error.Forbidden("Organization.NotAuthorized", "User is not authorized to view invitations"));

        // In a real implementation, invitations would be stored in a separate table
        // For now, return an empty list as a placeholder
        var invitations = new List<InvitationDto>();

        return Result<PendingInvitationsResult>.Success(new PendingInvitationsResult(
            invitations,
            0,
            request.PageNumber,
            request.PageSize
        ));
    }
}

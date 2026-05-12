using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Queries.GetUserProfile;

internal sealed class GetUserProfileQueryHandler : IQueryHandler<GetUserProfileQuery, Result<UserProfileDto>>
{
    private readonly IUserRepository _repository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembership;
    private readonly IOrganizationContext _organizationContext;

    public GetUserProfileQueryHandler(
        IUserRepository repository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembership,
        IOrganizationContext organizationContext)
    {
        _repository = repository;
        _currentUserService = currentUserService;
        _orgMembership = orgMembership;
        _organizationContext = organizationContext;
    }

    public async Task<Result<UserProfileDto>> Handle(GetUserProfileQuery query, CancellationToken ct)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<UserProfileDto>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        if (currentUserId != query.UserId && !_currentUserService.IsInRole(Roles.Admin))
        {
            // A user can view another member's profile only when they share an active
            // organisation (enforced via the X-Organization-Id request context).
            var isSameOrgMember =
                _organizationContext.HasOrganizationContext &&
                await _orgMembership.IsUserMemberOfOrganizationAsync(
                    _organizationContext.OrganizationId!.Value,
                    query.UserId,
                    ct);

            if (!isSameOrgMember)
                return Result<UserProfileDto>.Failure(
                    Error.Forbidden(ErrorCodes.UserNotFound, "User profile not found"));
        }

        var user = await _repository.GetByIdAsync(new UserId(query.UserId), ct);
        if (user is null)
            return Result<UserProfileDto>.Failure(Error.NotFound(ErrorCodes.UserNotFound, "User not found"));

        var roles = await ResolveRolesAsync(query.UserId, ct);

        var dto = new UserProfileDto(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            user.Status,
            user.Phone?.Value,
            user.Avatar,
            user.Bio,
            user.CreatedAt,
            user.UpdatedAt,
            roles);

        return Result<UserProfileDto>.Success(dto);
    }

    private async Task<IReadOnlyList<string>> ResolveRolesAsync(Guid userId, CancellationToken ct)
    {
        var orgIds = await _orgMembership.GetOrganizationIdsForUserAsync(userId, ct);
        if (orgIds.Count == 0)
            return new[] { Roles.Member };

        foreach (var orgId in orgIds)
        {
            var isAdminOrOwner = await _orgMembership.IsUserOrgAdminOrOwnerAsync(orgId, userId, ct);
            if (isAdminOrOwner)
                return new[] { Roles.Admin, Roles.Member };
        }

        return new[] { Roles.Member };
    }
}

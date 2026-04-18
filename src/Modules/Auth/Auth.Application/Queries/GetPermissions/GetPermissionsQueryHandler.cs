using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;

namespace Auth.Application.Queries.GetPermissions;

internal sealed class GetPermissionsQueryHandler : IQueryHandler<GetPermissionsQuery, Result<GetPermissionsDto>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _organizationMembership;

    public GetPermissionsQueryHandler(
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService organizationMembership)
    {
        _currentUserService = currentUserService;
        _organizationMembership = organizationMembership;
    }

    public async Task<Result<GetPermissionsDto>> Handle(
        GetPermissionsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
        {
            return Result<GetPermissionsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated."));
        }

        if (request.UserId != userId)
        {
            return Result<GetPermissionsDto>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "Cannot query permissions for another user."));
        }

        var normalizedRoles = _currentUserService.Roles
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedRoles.Count == 0)
        {
            normalizedRoles.Add(Roles.Member);
        }

        var effectivePermissions = normalizedRoles
            .SelectMany(Roles.GetPermissions)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var organizationIds = await _organizationMembership.GetOrganizationIdsForUserAsync(userId, cancellationToken);
        var organizationRoles = new Dictionary<Guid, string>();

        foreach (var organizationId in organizationIds)
        {
            var isAdminOrOwner = await _organizationMembership.IsUserOrgAdminOrOwnerAsync(
                organizationId,
                userId,
                cancellationToken);

            organizationRoles[organizationId] = isAdminOrOwner ? Roles.Admin : Roles.Member;
        }

        var dto = new GetPermissionsDto(normalizedRoles, effectivePermissions, organizationRoles);
        return Result<GetPermissionsDto>.Success(dto);
    }
}

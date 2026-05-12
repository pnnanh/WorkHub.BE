using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.Application.Queries.GetUserProfile;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Application.Queries.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler : IQueryHandler<GetCurrentUserQuery, Result<UserProfileDto>>
{
    private readonly IUserRepository _repository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembership;

    public GetCurrentUserQueryHandler(
        IUserRepository repository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembership)
    {
        _repository = repository;
        _currentUserService = currentUserService;
        _orgMembership = orgMembership;
    }

    public async Task<Result<UserProfileDto>> Handle(GetCurrentUserQuery query, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (userId is null)
            return Result<UserProfileDto>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User is not authenticated"));

        var user = await _repository.GetByIdAsync(new UserId(userId.Value), ct);
        if (user is null)
            return Result<UserProfileDto>.Failure(Error.NotFound(ErrorCodes.UserNotFound, "User not found"));

        var roles = await ResolveRolesAsync(userId.Value, ct);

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

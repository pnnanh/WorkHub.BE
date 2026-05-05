using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;

namespace Users.Application.Queries.GetUserPermissions;

internal sealed class GetUserPermissionsQueryHandler
    : IQueryHandler<GetUserPermissionsQuery, Result<UserPermissionsDto>>
{
    private readonly ICurrentUserService _currentUserService;

    public GetUserPermissionsQueryHandler(ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
    }

    public Task<Result<UserPermissionsDto>> Handle(
        GetUserPermissionsQuery query,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated)
        {
            return Task.FromResult(
                Result<UserPermissionsDto>.Failure(
                    Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated")));
        }

        var roles = _currentUserService.Roles.ToList();

        var permissions = roles
            .Where(Roles.RolePermissions.ContainsKey)
            .SelectMany(role => Roles.RolePermissions[role])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var dto = new UserPermissionsDto(
            roles.AsReadOnly(),
            permissions.AsReadOnly());

        return Task.FromResult(Result<UserPermissionsDto>.Success(dto));
    }
}

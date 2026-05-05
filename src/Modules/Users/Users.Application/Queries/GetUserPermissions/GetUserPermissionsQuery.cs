using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.GetUserPermissions;

public sealed record GetUserPermissionsQuery() : IQuery<Result<UserPermissionsDto>>;

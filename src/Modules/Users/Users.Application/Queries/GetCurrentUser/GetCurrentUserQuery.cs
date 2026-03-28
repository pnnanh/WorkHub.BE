using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Users.Application.Queries.GetUserProfile;

namespace Users.Application.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery() : IQuery<Result<UserProfileDto>>;

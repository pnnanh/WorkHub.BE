using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Application.Queries.GetUserProfile;

namespace Users.Application.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery() : IQuery<Result<UserProfileDto>>;

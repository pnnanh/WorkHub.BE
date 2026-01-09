using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Users.Application.Queries.GetUserProfile;

public record GetUserProfileQuery(Guid UserId) : IQuery<Result<UserProfileDto>>;

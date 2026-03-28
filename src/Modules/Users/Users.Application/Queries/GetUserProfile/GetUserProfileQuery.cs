using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.GetUserProfile;

public record GetUserProfileQuery(Guid UserId) : IQuery<Result<UserProfileDto>>;

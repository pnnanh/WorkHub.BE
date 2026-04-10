using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Users.Application.Queries.GetUserProfile;

namespace Users.Application.Queries.GetUsersByIds;

public sealed record GetUsersByIdsQuery(IReadOnlyList<Guid> UserIds)
    : IQuery<Result<List<UserProfileDto>>>;

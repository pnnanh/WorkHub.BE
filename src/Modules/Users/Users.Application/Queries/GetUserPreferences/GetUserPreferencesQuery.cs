using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Queries.GetUserPreferences;

public sealed record GetUserPreferencesQuery(Guid UserId) : IQuery<Result<UserPreferencesDto>>;

public sealed record UserPreferencesDto(
    Guid UserId,
    string? Theme,
    string? Language,
    string? TimeZone,
    bool EmailDigest,
    string? DateFormat
);

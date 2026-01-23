namespace Users.API.Requests;

public sealed record UpdateUserPreferencesRequest(
    Guid UserId,
    string? Theme,
    string? Language,
    string? TimeZone,
    bool EmailDigest,
    string? DateFormat
);

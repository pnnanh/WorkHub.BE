namespace Users.API.Requests;

public sealed record UpdateUserPreferencesRequest(
    string? Theme,
    string? Language,
    string? TimeZone,
    bool EmailDigest,
    string? DateFormat
);

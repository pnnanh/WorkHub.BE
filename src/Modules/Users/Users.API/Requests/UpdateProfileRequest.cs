namespace Users.API.Requests;

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? Avatar,
    string? Bio);

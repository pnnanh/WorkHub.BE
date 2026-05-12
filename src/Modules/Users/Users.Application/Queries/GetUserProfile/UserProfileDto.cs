using SharedKernel.Domain.Enums;

namespace Users.Application.Queries.GetUserProfile;

public record UserProfileDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    UserStatus Status,
    string? PhoneNumber,
    string? Avatar,
    string? Bio,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<string> Roles);

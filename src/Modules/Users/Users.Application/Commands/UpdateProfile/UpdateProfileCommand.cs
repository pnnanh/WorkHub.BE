using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.UpdateProfile;

public record UpdateProfileCommand(
    Guid UserId,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? Avatar,
    string? Bio
) : ICommand<Result>;

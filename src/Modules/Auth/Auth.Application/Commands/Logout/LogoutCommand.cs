using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.Logout;

public record LogoutCommand(
    Guid UserId,
    string RefreshToken,
    string? AccessToken = null
) : ICommand<Result>;

using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Auth.Application.Commands.Logout;

public record LogoutCommand(
    Guid UserId,
    string RefreshToken
) : ICommand<Result>;

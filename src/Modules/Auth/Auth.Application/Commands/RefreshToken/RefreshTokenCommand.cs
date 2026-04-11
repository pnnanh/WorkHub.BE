using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.RefreshToken;

public record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt
);

public record RefreshTokenCommand(
    string RefreshToken,
    string? AccessToken = null
) : ICommand<Result<RefreshTokenResponse>>;

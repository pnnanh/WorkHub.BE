using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Auth.Domain.Repositories;

namespace Auth.Application.Commands.Logout;

internal sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public LogoutCommandHandler(IRefreshTokenRepository refreshTokenRepository)
    {
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (token is null)
        {
            return Result.Failure(
                Error.NotFound("Auth.TokenNotFound", "Refresh token not found"));
        }

        if (token.UserId != request.UserId)
        {
            return Result.Failure(
                Error.Validation("Auth.TokenMismatch", "Token does not belong to user"));
        }

        var revokeResult = token.Revoke();
        if (revokeResult.IsFailure)
            return revokeResult;

        await _refreshTokenRepository.UpdateAsync(token, cancellationToken);

        return Result.Success();
    }
}

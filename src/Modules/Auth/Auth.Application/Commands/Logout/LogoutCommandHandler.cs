using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Auth.Domain.Repositories;
using SharedKernel.Application;

namespace Auth.Application.Commands.Logout;

internal sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public LogoutCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _dateTimeProvider = dateTimeProvider;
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

        var revokeResult = token.Revoke(_dateTimeProvider.UtcNow);
        if (revokeResult.IsFailure)
            return revokeResult;

        await _refreshTokenRepository.UpdateAsync(token, cancellationToken);

        return Result.Success();
    }
}

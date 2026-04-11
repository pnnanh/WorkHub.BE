using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Auth.Domain.Repositories;
using SharedKernel.Application;

namespace Auth.Application.Commands.Logout;

internal sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IAuthUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ITokenRevocationService _tokenRevocationService;

    public LogoutCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IAuthUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ITokenRevocationService tokenRevocationService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var token = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (token is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.AuthTokenNotFound, "Refresh token not found"));
        }

        if (token.UserId != request.UserId)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.AuthTokenMismatch, "Token does not belong to user"));
        }

        var revokeResult = token.Revoke(_dateTimeProvider.UtcNow);
        if (revokeResult.IsFailure)
            return revokeResult;

        await _refreshTokenRepository.UpdateAsync(token, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.AccessToken))
        {
            await _tokenRevocationService.RevokeAsync(request.AccessToken, cancellationToken);
        }

        return Result.Success();
    }
}

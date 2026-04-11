using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Auth.Domain.Repositories;
using SharedKernel.Application;
using RefreshTokenAggregate = Auth.Domain.Aggregates.RefreshToken;

namespace Auth.Application.Commands.RefreshToken;

internal sealed class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAuthUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ITokenRevocationService _tokenRevocationService;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IAuthUserLookupService authUserLookupService,
        IJwtTokenGenerator jwtTokenGenerator,
        IAuthUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ITokenRevocationService tokenRevocationService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _authUserLookupService = authUserLookupService;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _tokenRevocationService = tokenRevocationService;
    }

    public async Task<Result<RefreshTokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var oldToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (oldToken is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.NotFound(ErrorCodes.AuthInvalidRefreshToken, "Invalid refresh token"));
        }

        if (!oldToken.IsValid(_dateTimeProvider.UtcNow))
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Validation(ErrorCodes.AuthTokenExpired, "Refresh token is expired or revoked"));
        }

        var user = await _authUserLookupService.GetByIdAsync(oldToken.UserId, cancellationToken);
        if (user is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.NotFound(ErrorCodes.AuthUserNotFound, "User not found"));
        }

        var revokeResult = oldToken.Revoke(_dateTimeProvider.UtcNow);
        if (revokeResult.IsFailure)
            return Result<RefreshTokenResponse>.Failure(revokeResult.Error);

        await _refreshTokenRepository.UpdateAsync(oldToken, cancellationToken);

        var accessToken = _jwtTokenGenerator.Generate(
            user.UserId,
            user.Email,
            user.FirstName,
            user.LastName);

        var newRefreshTokenResult = RefreshTokenAggregate.Create(user.UserId, _dateTimeProvider.UtcNow, validityDays: 7);
        if (newRefreshTokenResult.IsFailure)
            return Result<RefreshTokenResponse>.Failure(newRefreshTokenResult.Error);

        await _refreshTokenRepository.AddAsync(newRefreshTokenResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.AccessToken))
        {
            await _tokenRevocationService.RevokeAsync(request.AccessToken, cancellationToken);
        }

        var response = new RefreshTokenResponse(
            accessToken,
            newRefreshTokenResult.Value.Token,
            newRefreshTokenResult.Value.ExpiresAt);

        return Result<RefreshTokenResponse>.Success(response);
    }
}

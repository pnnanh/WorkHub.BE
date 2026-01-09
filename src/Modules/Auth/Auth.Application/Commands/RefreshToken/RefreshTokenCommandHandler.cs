using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Auth.Application.Services;
using Auth.Domain.Repositories;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;
using RefreshTokenAggregate = Auth.Domain.Aggregates.RefreshToken;

namespace Auth.Application.Commands.RefreshToken;

internal sealed class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IUserRepository userRepository,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _userRepository = userRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<Result<RefreshTokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        // Get refresh token
        var oldToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (oldToken is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.NotFound("Auth.InvalidRefreshToken", "Invalid refresh token"));
        }

        // Validate token
        if (!oldToken.IsValid())
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Validation("Auth.TokenExpired", "Refresh token is expired or revoked"));
        }

        // Get user
        var user = await _userRepository.GetByIdAsync(new UserId(oldToken.UserId), cancellationToken);
        if (user is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.NotFound("Auth.UserNotFound", "User not found"));
        }

        // Revoke old token
        var revokeResult = oldToken.Revoke();
        if (revokeResult.IsFailure)
            return Result<RefreshTokenResponse>.Failure(revokeResult.Error);

        await _refreshTokenRepository.UpdateAsync(oldToken, cancellationToken);

        // Generate new tokens
        var accessToken = _jwtTokenGenerator.Generate(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName);

        var newRefreshTokenResult = RefreshTokenAggregate.Create(user.Id.Value, validityDays: 7);
        if (newRefreshTokenResult.IsFailure)
            return Result<RefreshTokenResponse>.Failure(newRefreshTokenResult.Error);

        await _refreshTokenRepository.AddAsync(newRefreshTokenResult.Value, cancellationToken);

        var response = new RefreshTokenResponse(
            accessToken,
            newRefreshTokenResult.Value.Token,
            newRefreshTokenResult.Value.ExpiresAt);

        return Result<RefreshTokenResponse>.Success(response);
    }
}

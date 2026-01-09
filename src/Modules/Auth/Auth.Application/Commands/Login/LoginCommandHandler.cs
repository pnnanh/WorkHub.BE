using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;
using Auth.Application.Services;
using Auth.Domain.Repositories;
using Users.Domain.Repositories;
using RefreshTokenAggregate = Auth.Domain.Aggregates.RefreshToken;

namespace Auth.Application.Commands.Login;

internal sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // Get user by email
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null)
        {
            return Result<LoginResponse>.Failure(
                Error.NotFound("Auth.InvalidCredentials", "Invalid email or password"));
        }

        // Check if user is active
        if (user.Status != UserStatus.Active)
        {
            return Result<LoginResponse>.Failure(
                Error.Validation("Auth.UserNotActive", "User account is not active. Please verify your email."));
        }

        // Verify password
        if (!user.VerifyPassword(request.Password))
        {
            return Result<LoginResponse>.Failure(
                Error.NotFound("Auth.InvalidCredentials", "Invalid email or password"));
        }

        // Generate JWT token (15 minutes)
        var accessToken = _jwtTokenGenerator.Generate(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName);

        // Generate refresh token (7 days)
        var refreshTokenResult = RefreshTokenAggregate.Create(user.Id.Value, validityDays: 7);
        if (refreshTokenResult.IsFailure)
            return Result<LoginResponse>.Failure(refreshTokenResult.Error);

        await _refreshTokenRepository.AddAsync(refreshTokenResult.Value, cancellationToken);

        var response = new LoginResponse(
            accessToken,
            refreshTokenResult.Value.Token,
            refreshTokenResult.Value.ExpiresAt,
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName);

        return Result<LoginResponse>.Success(response);
    }
}

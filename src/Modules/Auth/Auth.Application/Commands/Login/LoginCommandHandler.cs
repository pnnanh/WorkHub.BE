using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;
using SharedKernel.Application;
using Auth.Application.Services;
using Auth.Domain.Repositories;
using RefreshTokenAggregate = Auth.Domain.Aggregates.RefreshToken;

namespace Auth.Application.Commands.Login;

internal sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<LoginResponse>>
{
    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAuthUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public LoginCommandHandler(
        IAuthUserLookupService authUserLookupService,
        IRefreshTokenRepository refreshTokenRepository,
        IJwtTokenGenerator jwtTokenGenerator,
        IAuthUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _authUserLookupService = authUserLookupService;
        _refreshTokenRepository = refreshTokenRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var authResult = await _authUserLookupService.AuthenticateAsync(request.Email, request.Password, cancellationToken);
        if (authResult.IsFailure)
            return Result<LoginResponse>.Failure(authResult.Error);

        var user = authResult.Value;

        if (user.Status != UserStatus.Active)
        {
            return Result<LoginResponse>.Failure(
                Error.Validation(ErrorCodes.AuthUserNotActive, "User account is not active. Please verify your email."));
        }

        var accessToken = _jwtTokenGenerator.Generate(
            user.UserId,
            user.Email,
            user.FirstName,
            user.LastName);

        var refreshTokenResult = RefreshTokenAggregate.Create(user.UserId, _dateTimeProvider.UtcNow, validityDays: 7);
        if (refreshTokenResult.IsFailure)
            return Result<LoginResponse>.Failure(refreshTokenResult.Error);

        await _refreshTokenRepository.AddAsync(refreshTokenResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new LoginResponse(
            accessToken,
            refreshTokenResult.Value.Token,
            refreshTokenResult.Value.ExpiresAt,
            user.UserId,
            user.Email,
            user.FirstName,
            user.LastName);

        return Result<LoginResponse>.Success(response);
    }
}

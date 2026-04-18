using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using Auth.Application.Services;
using Auth.Domain.Aggregates;
using Auth.Domain.Repositories;
using RefreshTokenAggregate = Auth.Domain.Aggregates.RefreshToken;

namespace Auth.Application.Commands.Login;

internal sealed class LoginCommandHandler : ICommandHandler<LoginCommand, Result<LoginResponse>>
{
    private const int MaxActiveRefreshTokens = 5;
    private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    private const int MaxFailedLoginAttempts = 5;

    private readonly IAuthUserLookupService _authUserLookupService;
    private readonly ILoginAttemptRepository _loginAttemptRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IAuthUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public LoginCommandHandler(
        IAuthUserLookupService authUserLookupService,
        ILoginAttemptRepository loginAttemptRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IJwtTokenGenerator jwtTokenGenerator,
        IAuthUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _authUserLookupService = authUserLookupService;
        _loginAttemptRepository = loginAttemptRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var utcNow = _dateTimeProvider.UtcNow;
        var recentFailedAttempts = await _loginAttemptRepository.CountFailedAttemptsSinceAsync(
            request.Email,
            utcNow.Subtract(LockoutWindow),
            cancellationToken);

        if (recentFailedAttempts >= MaxFailedLoginAttempts)
        {
            return Result<LoginResponse>.Failure(
                Error.Validation(
                    ErrorCodes.AuthAccountLocked,
                    "Account temporarily locked due to too many failed attempts. Try again in 15 minutes."));
        }

        var authResult = await _authUserLookupService.AuthenticateAsync(request.Email, request.Password, cancellationToken);
        if (authResult.IsFailure)
        {
            await _loginAttemptRepository.AddAsync(
                LoginAttempt.Create(request.Email, isSuccessful: false, attemptedAt: utcNow),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<LoginResponse>.Failure(authResult.Error);
        }

        var user = authResult.Value;

        if (user.Status != UserStatus.Active)
        {
            return Result<LoginResponse>.Failure(
                Error.Validation(ErrorCodes.AuthUserNotActive, "User account is not active. Please verify your email."));
        }

        await _loginAttemptRepository.AddAsync(
            LoginAttempt.Create(request.Email, isSuccessful: true, attemptedAt: utcNow),
            cancellationToken);

        var activeRefreshTokens = await _refreshTokenRepository
            .GetActiveByUserIdAsync(user.UserId, cancellationToken);

        if (activeRefreshTokens.Count >= MaxActiveRefreshTokens)
        {
            var oldestActiveToken = activeRefreshTokens
                .OrderBy(token => token.CreatedAt)
                .First();

            var revokeResult = oldestActiveToken.Revoke(utcNow);
            if (revokeResult.IsFailure)
                return Result<LoginResponse>.Failure(revokeResult.Error);

            await _refreshTokenRepository.UpdateAsync(oldestActiveToken, cancellationToken);
        }

        var accessToken = _jwtTokenGenerator.Generate(
            user.UserId,
            user.Email,
            user.FirstName,
            user.LastName,
            await ResolveUserRolesAsync(user.UserId, cancellationToken));

        var refreshTokenResult = RefreshTokenAggregate.Create(user.UserId, utcNow, validityDays: 7);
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

    private async Task<List<string>> ResolveUserRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var roles = new List<string> { Roles.Member };
        var orgIds = await _orgMembershipService.GetOrganizationIdsForUserAsync(userId, cancellationToken);

        foreach (var orgId in orgIds)
        {
            if (await _orgMembershipService.IsUserOrgAdminOrOwnerAsync(orgId, userId, cancellationToken))
            {
                roles.Add(Roles.Admin);
                break;
            }
        }

        return roles;
    }
}

using Auth.Application.Services;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Persistence;
using BuildingBlocks.Results;
using Auth.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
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
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public RefreshTokenCommandHandler(
        IRefreshTokenRepository refreshTokenRepository,
        IAuthUserLookupService authUserLookupService,
        IJwtTokenGenerator jwtTokenGenerator,
        IAuthUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ITokenRevocationService tokenRevocationService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _authUserLookupService = authUserLookupService;
        _jwtTokenGenerator = jwtTokenGenerator;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _tokenRevocationService = tokenRevocationService;
        _orgMembershipService = orgMembershipService;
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
            user.LastName,
            await ResolveUserRolesAsync(user.UserId, cancellationToken));

        var newRefreshTokenResult = RefreshTokenAggregate.Create(user.UserId, _dateTimeProvider.UtcNow, validityDays: 7);
        if (newRefreshTokenResult.IsFailure)
            return Result<RefreshTokenResponse>.Failure(newRefreshTokenResult.Error);

        await _refreshTokenRepository.AddAsync(newRefreshTokenResult.Value, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            return Result<RefreshTokenResponse>.Failure(
                Error.Conflict(ErrorCodes.AuthTokenAlreadyUsed, "This refresh token has already been used. Please login again."));
        }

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

using Auth.Application.Services;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using AuthPasswordResetRequestResult = Auth.Application.Services.PasswordResetRequestResult;
using AuthVerificationStatusResult = Auth.Application.Services.VerificationStatusResult;

namespace Auth.Infrastructure.Services;

public sealed class AuthUserLookupService : IAuthUserLookupService
{
    private readonly IUserIdentityIntegrationService _identityService;

    public AuthUserLookupService(
        IUserIdentityIntegrationService identityService)
    {
        _identityService = identityService;
    }

    public async Task<Result<AuthUserInfo>> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var authResult = await _identityService.AuthenticateAsync(email, password, cancellationToken);
        if (authResult.IsFailure)
            return Result<AuthUserInfo>.Failure(authResult.Error);

        return Result<AuthUserInfo>.Success(ToUserInfo(authResult.Value));
    }

    public async Task<AuthUserInfo?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _identityService.GetByIdAsync(userId, cancellationToken);
        return user is null ? null : ToUserInfo(user);
    }

    public async Task<Result<Guid>> RegisterAsync(
        string email,
        string firstName,
        string lastName,
        string password,
        string? phoneNumber,
        CancellationToken cancellationToken = default)
    {
        return await _identityService.RegisterAsync(email, firstName, lastName, password, phoneNumber, cancellationToken);
    }

    public async Task<Result> ChangePasswordAsync(
        Guid userId,
        string oldPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        return await _identityService.ChangePasswordAsync(userId, oldPassword, newPassword, cancellationToken);
    }

    public async Task<AuthPasswordResetRequestResult> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var result = await _identityService.GeneratePasswordResetTokenAsync(email, cancellationToken);
        return new AuthPasswordResetRequestResult(result.UserExists, result.TokenGenerated, result.UserId);
    }

    public async Task<Result<Guid>> ResetPasswordAsync(
        string resetToken,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        return await _identityService.ResetPasswordAsync(resetToken, newPassword, cancellationToken);
    }

    public async Task<Result> VerifyEmailAsync(
        Guid userId,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        return await _identityService.VerifyEmailAsync(userId, verificationToken, cancellationToken);
    }

    public Task<Result> ResendVerificationAsync(
        string email,
        CancellationToken cancellationToken = default)
        => _identityService.ResendVerificationAsync(email, cancellationToken);

    public async Task<AuthVerificationStatusResult> GetVerificationStatusAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var result = await _identityService.GetVerificationStatusAsync(email, cancellationToken);
        return new AuthVerificationStatusResult(result.UserExists, result.IsVerified, result.VerificationTokenExpiresAt);
    }

    private static AuthUserInfo ToUserInfo(IntegrationUserInfo user)
        => new(
            user.UserId,
            user.Email,
            user.FirstName,
            user.LastName,
            user.Status);
}

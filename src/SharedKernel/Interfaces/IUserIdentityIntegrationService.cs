using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace SharedKernel.Interfaces;

public sealed record IntegrationUserInfo(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    UserStatus Status);

public sealed record PasswordResetRequestResult(
    bool UserExists,
    bool TokenGenerated,
    Guid? UserId);

public sealed record VerificationStatusResult(
    bool UserExists,
    bool IsVerified,
    DateTime? VerificationTokenExpiresAt);

public interface IUserIdentityIntegrationService
{
    Task<Result<IntegrationUserInfo>> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<IntegrationUserInfo?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> RegisterAsync(
        string email,
        string firstName,
        string lastName,
        string password,
        string? phoneNumber,
        CancellationToken cancellationToken = default);

    Task<Result> ChangePasswordAsync(
        Guid userId,
        string oldPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<PasswordResetRequestResult> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> ResetPasswordAsync(
        string resetToken,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<Result> VerifyEmailAsync(
        Guid userId,
        string verificationToken,
        CancellationToken cancellationToken = default);

    Task<Result> ResendVerificationAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<VerificationStatusResult> GetVerificationStatusAsync(
        string email,
        CancellationToken cancellationToken = default);
}

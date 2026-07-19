using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Results;
using BuildingBlocks.Validation;
using SharedKernel.Domain.ValueObjects;
using SharedKernel.Domain.Enums;
using Users.Domain.Events;

namespace Users.Domain.Aggregates;

public record UserId(Guid Value);

public class User : AggregateRoot<UserId>
{
    public Email Email { get; private set; } = default!;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserStatus Status { get; private set; } = UserStatus.Pending;
    public PhoneNumber? Phone { get; private set; }
    public string? Avatar { get; private set; }
    public string? Bio { get; private set; }
    public string? VerificationToken { get; private set; }
    public DateTime? VerificationTokenExpiresAt { get; private set; }
    public string? ResetToken { get; private set; }
    public DateTime? ResetTokenExpiresAt { get; private set; }

    private User() { }

    private User(UserId id, Email email, string firstName, string lastName, string passwordHash, string verificationToken, DateTime utcNow)
    {
        Id = id;
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        PasswordHash = passwordHash;
        Status = UserStatus.Pending;
        VerificationToken = verificationToken;
        VerificationTokenExpiresAt = utcNow.AddHours(24);
        CreatedAt = utcNow;

        RaiseDomainEvent(new UserRegisteredDomainEvent(Id.Value, Email.Value, FirstName, LastName, verificationToken));
        RaiseDomainEvent(new UserRegisteredIntegrationEvent(Id.Value, Email.Value, FirstName, LastName));
    }

    public static Result<User> Create(Email email, string firstName, string lastName, string rawPassword, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return Result<User>.Failure(Error.Validation(ErrorCodes.UserInvalidName, "First and last name are required"));

        var hashResult = SetPasswordInternal(rawPassword);
        if (hashResult.IsFailure)
            return Result<User>.Failure(hashResult.Error);

        var verificationToken = GenerateSecureToken();
        var user = new User(new UserId(Guid.NewGuid()), email, firstName.Trim(), lastName.Trim(), hashResult.Value, verificationToken, utcNow);
        return Result<User>.Success(user);
    }

    public Result VerifyEmail(string token, DateTime utcNow)
    {
        if (Status == UserStatus.Active)
            return Result.Failure(Error.Validation(ErrorCodes.UserAlreadyVerified, "Email is already verified"));

        if (string.IsNullOrWhiteSpace(VerificationToken))
            return Result.Failure(Error.Validation(ErrorCodes.UserNoVerificationToken, "No verification token found"));

        if (utcNow > VerificationTokenExpiresAt)
            return Result.Failure(Error.Validation(ErrorCodes.UserTokenExpired, "Verification token has expired"));

        if (!VerificationToken.Equals(token, StringComparison.Ordinal))
            return Result.Failure(Error.Validation(ErrorCodes.UserInvalidToken, "Invalid verification token"));

        Status = UserStatus.Active;
        VerificationToken = null;
        VerificationTokenExpiresAt = null;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserActivatedDomainEvent(Id.Value, UpdatedAt.Value));

        return Result.Success();
    }

    public Result ResendVerification(DateTime utcNow)
    {
        if (Status == UserStatus.Active)
            return Result.Failure(Error.Validation(ErrorCodes.UserAlreadyVerified, "Email is already verified"));

        var verificationToken = GenerateSecureToken();
        VerificationToken = verificationToken;
        VerificationTokenExpiresAt = utcNow.AddHours(24);
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserVerificationResentDomainEvent(
            Id.Value,
            Email.Value,
            FirstName,
            LastName,
            verificationToken));

        return Result.Success();
    }

    public Result UpdateProfile(string firstName, string lastName, PhoneNumber? phone, string? avatar, string? bio, DateTime utcNow)
    {
        if (Status != UserStatus.Active)
            return Result.Failure(Error.Validation(ErrorCodes.UserNotActive, "Only active users can update profile"));

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            return Result.Failure(Error.Validation(ErrorCodes.UserInvalidName, "First and last name are required"));

        if (!string.IsNullOrWhiteSpace(bio) && bio.Length > 500)
            return Result.Failure(Error.Validation(ErrorCodes.UserBioTooLong, "Bio cannot exceed 500 characters"));

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = phone;
        Avatar = avatar;
        Bio = bio is not null ? TextSanitizer.SanitizePlainText(bio) : null;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserProfileUpdatedDomainEvent(Id.Value, FirstName, LastName, Phone?.Value, UpdatedAt.Value));
        RaiseDomainEvent(new UserProfileUpdatedIntegrationEvent(Id.Value, FirstName, LastName, Phone?.Value, UpdatedAt.Value));

        return Result.Success();
    }

    public Result ChangePassword(string oldPassword, string newPassword, DateTime utcNow)
    {
        if (!VerifyPassword(oldPassword))
            return Result.Failure(Error.Validation(ErrorCodes.UserInvalidPassword, "Current password is incorrect"));

        if (oldPassword == newPassword)
            return Result.Failure(Error.Validation(ErrorCodes.UserSamePassword, "New password must be different from current password"));

        var hashResult = SetPasswordInternal(newPassword);
        if (hashResult.IsFailure)
            return Result<User>.Failure(hashResult.Error);

        PasswordHash = hashResult.Value;
        UpdatedAt = utcNow;

        return Result.Success();
    }

    public Result<string> GeneratePasswordResetToken(DateTime utcNow)
    {
        if (Status != UserStatus.Active)
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserNotActive, "Only active users can reset password"));

        var token = GenerateSecureToken();
        ResetToken = token;
        ResetTokenExpiresAt = utcNow.AddHours(1);
        UpdatedAt = utcNow;

        RaiseDomainEvent(new PasswordResetTokenGeneratedDomainEvent(
            Id.Value,
            Email.Value,
            token,
            ResetTokenExpiresAt.Value));

        return Result<string>.Success(token);
    }

    public Result ResetPassword(string token, string newPassword, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(ResetToken))
            return Result.Failure(Error.Validation(ErrorCodes.UserNoResetToken, "No reset token found"));

        if (utcNow > ResetTokenExpiresAt)
            return Result.Failure(Error.Validation(ErrorCodes.UserTokenExpired, "Reset token has expired"));

        if (!ResetToken.Equals(token, StringComparison.Ordinal))
            return Result.Failure(Error.Validation(ErrorCodes.UserInvalidToken, "Invalid reset token"));

        var hashResult = SetPasswordInternal(newPassword);
        if (hashResult.IsFailure)
            return Result.Failure(hashResult.Error);

        PasswordHash = hashResult.Value;
        ResetToken = null;
        ResetTokenExpiresAt = null;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new PasswordResetCompletedDomainEvent(Id.Value, Email.Value, utcNow));

        return Result.Success();
    }

    public Result Deactivate(string reason, DateTime utcNow)
    {
        if (Status == UserStatus.Inactive)
            return Result.Failure(Error.Validation(ErrorCodes.UserAlreadyInactive, "User is already inactive"));

        if (string.IsNullOrWhiteSpace(reason))
            return Result.Failure(Error.Validation(ErrorCodes.UserReasonRequired, "Deactivation reason is required"));

        Status = UserStatus.Inactive;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserDeactivatedDomainEvent(Id.Value, reason, UpdatedAt.Value));
        RaiseDomainEvent(new UserDeactivatedIntegrationEvent(Id.Value, reason, UpdatedAt.Value));

        return Result.Success();
    }

    public Result Activate(DateTime utcNow)
    {
        if (Status == UserStatus.Active)
            return Result.Failure(Error.Validation(ErrorCodes.UserAlreadyActive, "User is already active"));

        Status = UserStatus.Active;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserActivatedDomainEvent(Id.Value, UpdatedAt.Value));

        return Result.Success();
    }

    public Result Suspend(string? reason, DateTime utcNow)
    {
        if (Status == UserStatus.Suspended)
            return Result.Failure(Error.Validation(ErrorCodes.UserAlreadySuspended, "User is already suspended"));

        Status = UserStatus.Suspended;
        UpdatedAt = utcNow;

        RaiseDomainEvent(new UserSuspendedDomainEvent(Id.Value, reason, UpdatedAt.Value));

        return Result.Success();
    }

    public bool VerifyPassword(string password)
    {
        return PasswordHashing.Verify(password, PasswordHash);
    }

    /// <summary>
    /// Performs a constant-time dummy password verification to prevent user enumeration via timing.
    /// Call this when the user is not found so the response time matches a found-but-wrong-password path.
    /// </summary>
    public static void PerformDummyPasswordVerification(string password)
    {
        // A syntactically valid PBKDF2 hash so the verification loop runs to completion.
        // The result is always false and is intentionally discarded.
        const string dummyHash = "10000.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
        PasswordHashing.Verify(password, dummyHash);
    }

    private static Result<string> SetPasswordInternal(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserPasswordEmpty, "Password is required"));
        if (password.Length < 8)
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserPasswordLength, "Password must be at least 8 characters"));
        if (!password.Any(char.IsUpper))
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserPasswordUpper, "Password must contain uppercase"));
        if (!password.Any(char.IsLower))
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserPasswordLower, "Password must contain lowercase"));
        if (!password.Any(char.IsDigit))
            return Result<string>.Failure(Error.Validation(ErrorCodes.UserPasswordDigit, "Password must contain digit"));

        var hash = PasswordHashing.Hash(password);
        return Result<string>.Success(hash);
    }

    private static string GenerateSecureToken()
    {
        var bytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }
}

internal static class PasswordHashing
{
    private const int Iterations = 10000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public static string Hash(string password)
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var salt = new byte[SaltSize];
        rng.GetBytes(salt);
        var key = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string hash)
    {
        var parts = hash.Split('.');
        if (parts.Length != 3) return false;
        if (!int.TryParse(parts[0], out var iterations)) return false;
        var salt = Convert.FromBase64String(parts[1]);
        var key = Convert.FromBase64String(parts[2]);
        var computed = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            key.Length);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(computed, key);
    }
}

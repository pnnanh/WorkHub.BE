using BuildingBlocks.Results;
using SharedKernel.Application;
using SharedKernel.Domain.ValueObjects;
using SharedKernel.Interfaces;
using Users.Application;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Users.Infrastructure.Services;

public sealed class UserIdentityIntegrationService : IUserIdentityIntegrationService
{
    private readonly IUserRepository _userRepository;
    private readonly IUsersUnitOfWork _usersUnitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UserIdentityIntegrationService(
        IUserRepository userRepository,
        IUsersUnitOfWork usersUnitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _usersUnitOfWork = usersUnitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<IntegrationUserInfo>> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            // Always perform password hashing to prevent timing-based user enumeration
            User.PerformDummyPasswordVerification(password);
            return Result<IntegrationUserInfo>.Failure(
                Error.Unauthorized(ErrorCodes.AuthInvalidCredentials, "Invalid email or password"));
        }

        if (!user.VerifyPassword(password))
        {
            return Result<IntegrationUserInfo>.Failure(
                Error.Unauthorized(ErrorCodes.AuthInvalidCredentials, "Invalid email or password"));
        }

        return Result<IntegrationUserInfo>.Success(ToUserInfo(user));
    }

    public async Task<IntegrationUserInfo?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        return user is null ? null : ToUserInfo(user);
    }

    public async Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        return user is not null;
    }

    public async Task<Result<Guid>> RegisterAsync(
        string email,
        string firstName,
        string lastName,
        string password,
        string? phoneNumber,
        CancellationToken cancellationToken = default)
    {
        var emailExists = await _userRepository.ExistsAsync(email, cancellationToken);
        if (emailExists)
        {
            return Result<Guid>.Failure(
                Error.Conflict(ErrorCodes.AuthEmailExists, "Email is already registered"));
        }

        var emailResult = Email.Create(email);
        if (emailResult.IsFailure)
            return Result<Guid>.Failure(emailResult.Error);

        var userResult = User.Create(emailResult.Value, firstName, lastName, password, _dateTimeProvider.UtcNow);
        if (userResult.IsFailure)
            return Result<Guid>.Failure(userResult.Error);

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var phoneResult = PhoneNumber.Create(phoneNumber);
            if (phoneResult.IsSuccess)
                userResult.Value.UpdateProfile(firstName, lastName, phoneResult.Value, null, null, _dateTimeProvider.UtcNow);
        }

        await _userRepository.AddAsync(userResult.Value, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(userResult.Value.Id.Value);
    }

    public async Task<Result> ChangePasswordAsync(
        Guid userId,
        string oldPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.AuthUserNotFound, "User not found"));
        }

        var changeResult = user.ChangePassword(oldPassword, newPassword, _dateTimeProvider.UtcNow);
        if (changeResult.IsFailure)
            return changeResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<PasswordResetRequestResult> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
            return new PasswordResetRequestResult(false, false, null);

        var tokenResult = user.GeneratePasswordResetToken(_dateTimeProvider.UtcNow);
        if (tokenResult.IsFailure)
            return new PasswordResetRequestResult(true, false, user.Id.Value);

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return new PasswordResetRequestResult(true, true, user.Id.Value);
    }

    public async Task<Result<Guid>> ResetPasswordAsync(
        string resetToken,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByResetTokenAsync(resetToken, cancellationToken);
        if (user is null)
        {
            return Result<Guid>.Failure(
                Error.NotFound(ErrorCodes.AuthInvalidToken, "Invalid or expired reset token"));
        }

        var resetResult = user.ResetPassword(resetToken, newPassword, _dateTimeProvider.UtcNow);
        if (resetResult.IsFailure)
            return Result<Guid>.Failure(resetResult.Error);

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(user.Id.Value);
    }

    public async Task<Result> VerifyEmailAsync(
        Guid userId,
        string verificationToken,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(new UserId(userId), cancellationToken);
        if (user is null)
        {
            return Result.Failure(
                Error.NotFound(ErrorCodes.AuthUserNotFound, "User not found"));
        }

        var verifyResult = user.VerifyEmail(verificationToken, _dateTimeProvider.UtcNow);
        if (verifyResult.IsFailure)
            return verifyResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> ResendVerificationAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            return Result.Success();
        }

        var resendResult = user.ResendVerification(_dateTimeProvider.UtcNow);
        if (resendResult.IsFailure)
            return resendResult;

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _usersUnitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<VerificationStatusResult> GetVerificationStatusAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null)
            return new VerificationStatusResult(false, false, null);

        return new VerificationStatusResult(
            UserExists: true,
            IsVerified: user.Status == SharedKernel.Domain.Enums.UserStatus.Active,
            VerificationTokenExpiresAt: user.VerificationTokenExpiresAt);
    }

    private static IntegrationUserInfo ToUserInfo(User user)
        => new(
            user.Id.Value,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            user.Status);
}

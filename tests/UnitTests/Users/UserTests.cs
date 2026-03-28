using FluentAssertions;
using SharedKernel.Domain.Enums;
using SharedKernel.Domain.ValueObjects;
using System.Reflection;
using Users.Domain.Aggregates;

namespace UnitTests.Users;

public class UserTests
{
    [Fact(DisplayName = "AUTH-P0-03 Create user should enforce password policy")]
    public void Create_ShouldFail_WhenPasswordDoesNotMeetPolicy()
    {
        var email = Email.Create("test.user@workhub.local").Value;

        var result = User.Create(email, "Test", "User", "weak", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().StartWith("User.Password.");
    }

    [Fact(DisplayName = "AUTH-P0-04 Verify email with valid token should activate user")]
    public void VerifyEmail_ShouldActivateUser_WhenTokenIsValid()
    {
        var user = CreatePendingUser();
        var token = user.VerificationToken!;

        var result = user.VerifyEmail(token, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        user.Status.Should().Be(UserStatus.Active);
        user.VerificationToken.Should().BeNull();
        user.VerificationTokenExpiresAt.Should().BeNull();
    }

    [Fact(DisplayName = "AUTH-P0-05 Verify email with invalid token should fail")]
    public void VerifyEmail_ShouldFail_WhenTokenIsInvalid()
    {
        var user = CreatePendingUser();

        var result = user.VerifyEmail("invalid-token", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidToken");
        user.Status.Should().Be(UserStatus.Pending);
    }

    [Fact(DisplayName = "AUTH-P0-09 Change password should fail with wrong old password")]
    public void ChangePassword_ShouldFail_WhenOldPasswordIsWrong()
    {
        var user = CreateActiveUser();

        var result = user.ChangePassword("WrongOldPass1", "NewStrongPass1", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidPassword");
    }

    [Fact(DisplayName = "AUTH-P0-09 Change password should fail when new password equals old password")]
    public void ChangePassword_ShouldFail_WhenNewPasswordIsSameAsOldPassword()
    {
        var user = CreateActiveUser();

        var result = user.ChangePassword("StrongPass1", "StrongPass1", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.SamePassword");
    }

    [Fact(DisplayName = "AUTH-P0-09 Change password should succeed with correct old password")]
    public void ChangePassword_ShouldSucceed_WhenInputIsValid()
    {
        var user = CreateActiveUser();

        var result = user.ChangePassword("StrongPass1", "NewStrongPass1", DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        user.VerifyPassword("NewStrongPass1").Should().BeTrue();
    }

    [Fact(DisplayName = "AUTH-P0-11 Reset password token should be single-use")]
    public void ResetPassword_ShouldFail_WhenTokenUsedSecondTime()
    {
        var user = CreateActiveUser();
        var token = user.GeneratePasswordResetToken(DateTime.UtcNow).Value;
        user.ResetPassword(token, "NewStrongPass1", DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var secondUseResult = user.ResetPassword(token, "NewStrongPass2", DateTime.UtcNow);

        secondUseResult.IsFailure.Should().BeTrue();
        secondUseResult.Error.Code.Should().Be("User.NoResetToken");
    }

    [Fact(DisplayName = "AUTH-P0-11 Reset password token should expire after 1 hour")]
    public void ResetPassword_ShouldFail_WhenTokenExpired()
    {
        var user = CreateActiveUser();
        var token = user.GeneratePasswordResetToken(DateTime.UtcNow).Value;
        SetProperty(user, nameof(User.ResetTokenExpiresAt), DateTime.UtcNow.AddSeconds(-1));

        var result = user.ResetPassword(token, "NewStrongPass1", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.TokenExpired");
    }

    [Fact(DisplayName = "USERS-P0-04 Update profile should validate bio length")]
    public void UpdateProfile_ShouldFail_WhenBioTooLong()
    {
        var user = CreateActiveUser();
        var tooLongBio = new string('a', 501);

        var result = user.UpdateProfile("Updated", "User", null, null, tooLongBio, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.BioTooLong");
    }

    [Fact(DisplayName = "USERS-P0-05 Deactivate user should block profile update")]
    public void UpdateProfile_ShouldFail_WhenUserIsInactive()
    {
        var user = CreateActiveUser();
        var phone = PhoneNumber.Create("+84901111222").Value;
        user.Deactivate("MVP deactivation", DateTime.UtcNow);

        var result = user.UpdateProfile("Updated", "User", phone, "https://cdn/avatar.png", "profile", DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NotActive");
    }

    [Fact(DisplayName = "USERS-P0-06 Deactivate already inactive user should fail")]
    public void Deactivate_ShouldFail_WhenUserAlreadyInactive()
    {
        var user = CreateActiveUser();
        user.Deactivate("MVP deactivation", DateTime.UtcNow);

        var secondDeactivateResult = user.Deactivate("MVP deactivation", DateTime.UtcNow);

        secondDeactivateResult.IsFailure.Should().BeTrue();
        secondDeactivateResult.Error.Code.Should().Be("User.AlreadyInactive");
    }

    [Fact(DisplayName = "USERS-P0-07 Activate user should move status to Active")]
    public void Activate_ShouldSucceed_WhenUserIsInactive()
    {
        var user = CreateActiveUser();
        user.Deactivate("MVP deactivation", DateTime.UtcNow);

        var result = user.Activate(DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        user.Status.Should().Be(UserStatus.Active);
    }

    private static User CreatePendingUser()
    {
        var email = Email.Create($"pending-{Guid.NewGuid():N}@workhub.local").Value;
        return User.Create(email, "Pending", "User", "StrongPass1", DateTime.UtcNow).Value;
    }

    private static User CreateActiveUser()
    {
        var user = CreatePendingUser();
        user.VerifyEmail(user.VerificationToken!, DateTime.UtcNow);
        return user;
    }

    private static void SetProperty(User user, string propertyName, DateTime? value)
    {
        var property = typeof(User).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        property.Should().NotBeNull();
        property!.SetValue(user, value);
    }
}

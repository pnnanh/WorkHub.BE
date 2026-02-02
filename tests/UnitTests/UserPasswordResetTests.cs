using Xunit;
using FluentAssertions;
using SharedKernel.Domain.ValueObjects;
using Users.Domain.Aggregates;
using UserDomainEvents = Users.Domain.Events;

namespace UnitTests.Users.Domain;

/// <summary>
/// Unit tests for User password reset functionality
/// </summary>
public class UserPasswordResetTests
{
    [Fact]
    public void GeneratePasswordResetToken_WhenUserIsActive_ShouldSucceed()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);

        // Act
        var result = user.GeneratePasswordResetToken();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNullOrEmpty();
        user.ResetToken.Should().Be(result.Value);
        user.ResetTokenExpiresAt.Should().NotBeNull();
        user.ResetTokenExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddHours(1), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void GeneratePasswordResetToken_WhenUserIsNotActive_ShouldFail()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;

        // Act
        var result = user.GeneratePasswordResetToken();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NotActive");
    }

    [Fact]
    public void GeneratePasswordResetToken_ShouldRaiseDomainEvent()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);

        // Act
        var result = user.GeneratePasswordResetToken();

        // Assert
        user.DomainEvents.Should().HaveCount(3); // UserRegistered, UserActivated, PasswordResetTokenGenerated
        var resetEvent = user.DomainEvents.Last();
        resetEvent.Should().BeOfType<UserDomainEvents.PasswordResetTokenGeneratedDomainEvent>();
    }

    [Fact]
    public void ResetPassword_WithValidToken_ShouldSucceed()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "OldPassword123!").Value;
        user.VerifyEmail(user.VerificationToken!);
        var token = user.GeneratePasswordResetToken().Value;

        // Act
        var result = user.ResetPassword(token, "NewPassword456!");

        // Assert
        result.IsSuccess.Should().BeTrue();
        user.ResetToken.Should().BeNull();
        user.ResetTokenExpiresAt.Should().BeNull();
    }

    [Fact]
    public void ResetPassword_WithInvalidToken_ShouldFail()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);
        user.GeneratePasswordResetToken();

        // Act
        var result = user.ResetPassword("invalid-token", "NewPassword456!");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.InvalidToken");
    }

    [Fact]
    public void ResetPassword_WhenNoTokenExists_ShouldFail()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);

        // Act
        var result = user.ResetPassword("some-token", "NewPassword456!");

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NoResetToken");
    }

    [Fact]
    public void ResetPassword_ShouldRaisePasswordResetCompletedEvent()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);
        var token = user.GeneratePasswordResetToken().Value;

        // Act
        user.ResetPassword(token, "NewPassword456!");

        // Assert
        var resetCompletedEvent = user.DomainEvents.Last();
        resetCompletedEvent.Should().BeOfType<UserDomainEvents.PasswordResetCompletedDomainEvent>();
    }

    [Fact]
    public void ResetPassword_WithWeakPassword_ShouldFail()
    {
        // Arrange
        var email = Email.Create("test@example.com").Value;
        var user = User.Create(email, "John", "Doe", "Password123!").Value;
        user.VerifyEmail(user.VerificationToken!);
        var token = user.GeneratePasswordResetToken().Value;

        // Act
        var result = user.ResetPassword(token, "weak");

        // Assert
        result.IsFailure.Should().BeTrue();
        user.ResetToken.Should().NotBeNull(); // Token still exists on validation failure
    }
}

using FluentAssertions;
using SharedKernel.Domain.ValueObjects;
using Teams.Domain.ValueObjects;

namespace UnitTests.SharedKernel;

public class ValueObjectParsingTests
{
    [Fact(DisplayName = "SER-P0-01 Email parse should fail for whitespace input")]
    public void Email_Create_ShouldFail_WhenInputIsWhitespace()
    {
        var result = Email.Create("   ");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.Empty");
    }

    [Fact(DisplayName = "SER-P0-02 Email parse should fail for invalid format")]
    public void Email_Create_ShouldFail_WhenFormatIsInvalid()
    {
        var result = Email.Create("invalid-email-format");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Email.InvalidFormat");
    }

    [Fact(DisplayName = "SER-P0-03 Email parse should normalize valid special-character email")]
    public void Email_Create_ShouldSucceed_ForValidSpecialCharacterEmail()
    {
        var result = Email.Create("User.Name+Tag@WorkHub.Local");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("user.name+tag@workhub.local");
    }

    [Fact(DisplayName = "SER-P0-04 Phone parse should fail for invalid characters")]
    public void PhoneNumber_Create_ShouldFail_WhenContainsInvalidCharacters()
    {
        var result = PhoneNumber.Create("+84ABC12345");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PhoneNumber.InvalidFormat");
    }

    [Fact(DisplayName = "SER-P0-05 Phone parse should allow normalized separators")]
    public void PhoneNumber_Create_ShouldSucceed_WithValidDecoratedInput()
    {
        var result = PhoneNumber.Create("(+84) 901-111-222");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("+84901111222");
    }

    [Fact(DisplayName = "SER-P0-06 Team name should support unicode and trim")]
    public void TeamName_Create_ShouldSucceed_ForUnicodeInput()
    {
        var result = TeamName.Create("  Đội Kỹ Thuật 🚀  ");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("Đội Kỹ Thuật 🚀");
    }
}

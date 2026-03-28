using Auth.Domain.Aggregates;
using FluentAssertions;

namespace UnitTests.Auth;

public class RefreshTokenTests
{
    [Fact(DisplayName = "AUTH-P0-08 Create refresh token should be valid until revoked")]
    public void Create_ShouldReturnValidToken_WhenInputIsValid()
    {
        var userId = Guid.NewGuid();

        var result = RefreshToken.Create(userId, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.UserId.Should().Be(userId);
        result.Value.Token.Should().NotBeNullOrWhiteSpace();
        result.Value.IsRevoked.Should().BeFalse();
        result.Value.IsValid(DateTime.UtcNow).Should().BeTrue();
    }

    [Fact(DisplayName = "AUTH-P0-08 Expired refresh token should be invalid")]
    public void IsValid_ShouldReturnFalse_WhenTokenExpired()
    {
        var result = RefreshToken.Create(Guid.NewGuid(), DateTime.UtcNow, validityDays: -1);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsExpired(DateTime.UtcNow).Should().BeTrue();
        result.Value.IsValid(DateTime.UtcNow).Should().BeFalse();
    }

    [Fact(DisplayName = "AUTH-P0-12 Revoke refresh token should invalidate token")]
    public void Revoke_ShouldInvalidateToken_WhenTokenIsActive()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), DateTime.UtcNow).Value;

        var revokeResult = token.Revoke(DateTime.UtcNow);

        revokeResult.IsSuccess.Should().BeTrue();
        token.IsRevoked.Should().BeTrue();
        token.RevokedAt.Should().NotBeNull();
        token.IsValid(DateTime.UtcNow).Should().BeFalse();
    }

    [Fact(DisplayName = "AUTH-P0-12 Revoke refresh token should fail when token already revoked")]
    public void Revoke_ShouldFail_WhenTokenAlreadyRevoked()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), DateTime.UtcNow).Value;
        token.Revoke(DateTime.UtcNow);

        var secondRevokeResult = token.Revoke(DateTime.UtcNow);

        secondRevokeResult.IsFailure.Should().BeTrue();
        secondRevokeResult.Error.Code.Should().Be("RefreshToken.AlreadyRevoked");
    }

    [Fact(DisplayName = "AUTH-P0-08 Create refresh token should fail when user id is empty")]
    public void Create_ShouldFail_WhenUserIdIsEmpty()
    {
        var result = RefreshToken.Create(Guid.Empty, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("RefreshToken.InvalidUser");
    }
}

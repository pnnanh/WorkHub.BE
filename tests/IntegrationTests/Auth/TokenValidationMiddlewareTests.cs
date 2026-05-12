using BuildingBlocks.Results;
using FluentAssertions;
using Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using System.Security.Claims;
using System.Text.Json;
using WebApi.Middlewares;

namespace IntegrationTests.Auth;

public sealed class TokenValidationMiddlewareTests
{
    [Fact(DisplayName = "PHASE5-SEC-05 Middleware should reject blacklisted access token")]
    public async Task InvokeAsync_ShouldReturnUnauthorized_WhenTokenIsBlacklisted()
    {
        var nextTracker = new NextCallTracker();
        var middleware = CreateMiddleware(nextTracker);
        var context = CreateAuthenticatedContext(Guid.NewGuid(), "revoked-token", withIat: true);
        var tokenBlacklist = new TestTokenBlacklistService
        {
            IsTokenBlacklisted = true
        };
        var userIdentity = new TestUserIdentityIntegrationService
        {
            User = CreateUser(UserStatus.Active)
        };

        await middleware.InvokeAsync(context, tokenBlacklist, userIdentity);

        nextTracker.Called.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        var payload = await ReadResponseBodyAsync(context);
        payload.GetProperty("errorCode").GetString().Should().Be(ErrorCodes.AuthTokenRevoked);
    }

    [Fact(DisplayName = "PHASE5-SEC-06 Middleware should reject session after global user revocation")]
    public async Task InvokeAsync_ShouldReturnUnauthorized_WhenUserSessionsWereGloballyRevoked()
    {
        var userId = Guid.NewGuid();
        var nextTracker = new NextCallTracker();
        var middleware = CreateMiddleware(nextTracker);
        var context = CreateAuthenticatedContext(userId, "still-valid-token", withIat: true);
        var tokenBlacklist = new TestTokenBlacklistService
        {
            AreUserTokensBlacklisted = true
        };
        var userIdentity = new TestUserIdentityIntegrationService
        {
            User = CreateUser(UserStatus.Active, userId)
        };

        await middleware.InvokeAsync(context, tokenBlacklist, userIdentity);

        nextTracker.Called.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        var payload = await ReadResponseBodyAsync(context);
        payload.GetProperty("errorCode").GetString().Should().Be(ErrorCodes.AuthSessionInvalidated);
    }

    [Fact(DisplayName = "PHASE5-SEC-07 Middleware should reject inactive user sessions")]
    public async Task InvokeAsync_ShouldReturnUnauthorized_WhenUserIsNotActive()
    {
        var userId = Guid.NewGuid();
        var nextTracker = new NextCallTracker();
        var middleware = CreateMiddleware(nextTracker);
        var context = CreateAuthenticatedContext(userId, "active-token", withIat: false);
        var tokenBlacklist = new TestTokenBlacklistService();
        var userIdentity = new TestUserIdentityIntegrationService
        {
            User = CreateUser(UserStatus.Suspended, userId)
        };

        await middleware.InvokeAsync(context, tokenBlacklist, userIdentity);

        nextTracker.Called.Should().BeFalse();
        context.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        var payload = await ReadResponseBodyAsync(context);
        payload.GetProperty("errorCode").GetString().Should().Be(ErrorCodes.AuthSessionInvalidated);
    }

    [Fact(DisplayName = "PHASE5-SEC-08 Middleware should allow active non-revoked session")]
    public async Task InvokeAsync_ShouldCallNext_WhenTokenAndUserSessionAreValid()
    {
        var userId = Guid.NewGuid();
        var nextTracker = new NextCallTracker();
        var middleware = CreateMiddleware(nextTracker);
        var context = CreateAuthenticatedContext(userId, "valid-token", withIat: true);
        var tokenBlacklist = new TestTokenBlacklistService();
        var userIdentity = new TestUserIdentityIntegrationService
        {
            User = CreateUser(UserStatus.Active, userId)
        };

        await middleware.InvokeAsync(context, tokenBlacklist, userIdentity);

        nextTracker.Called.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    private static TokenValidationMiddleware CreateMiddleware(NextCallTracker nextTracker)
    {
        return new TokenValidationMiddleware(_ =>
        {
            nextTracker.Called = true;
            return Task.CompletedTask;
        });
    }

    private static DefaultHttpContext CreateAuthenticatedContext(Guid userId, string token, bool withIat)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString())
        };

        if (withIat)
        {
            var iat = DateTimeOffset.UtcNow.AddMinutes(-5).ToUnixTimeSeconds().ToString();
            claims.Add(new Claim("iat", iat));
        }

        var identity = new ClaimsIdentity(claims, authenticationType: "Bearer");
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };
        context.Request.Path = "/api/v1/protected";
        context.Request.Headers.Authorization = $"Bearer {token}";
        context.Response.Body = new MemoryStream();

        return context;
    }

    private static IntegrationUserInfo CreateUser(UserStatus status, Guid? userId = null)
    {
        return new IntegrationUserInfo(
            userId ?? Guid.NewGuid(),
            "user@workhub.local",
            "Test",
            "User",
            status);
    }

    private static async Task<JsonElement> ReadResponseBodyAsync(DefaultHttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseJson = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var document = JsonDocument.Parse(responseJson);
        return document.RootElement.Clone();
    }

    private sealed class TestTokenBlacklistService : ITokenBlacklistService
    {
        public bool IsTokenBlacklisted { get; init; }
        public bool AreUserTokensBlacklisted { get; init; }

        public Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<bool> IsBlacklistedAsync(string token, CancellationToken cancellationToken = default)
            => Task.FromResult(IsTokenBlacklisted);

        public Task BlacklistUserTokensAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<bool> AreUserTokensBlacklistedAsync(Guid userId, DateTime tokenIssuedAt, CancellationToken cancellationToken = default)
            => Task.FromResult(AreUserTokensBlacklisted);
    }

    private sealed class NextCallTracker
    {
        public bool Called { get; set; }
    }

    private sealed class TestUserIdentityIntegrationService : IUserIdentityIntegrationService
    {
        public IntegrationUserInfo? User { get; init; }

        public Task<Result<IntegrationUserInfo>> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IntegrationUserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(User);

        public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result<Guid>> RegisterAsync(string email, string firstName, string lastName, string password, string? phoneNumber, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> ChangePasswordAsync(Guid userId, string oldPassword, string newPassword, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PasswordResetRequestResult> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result<Guid>> ResetPasswordAsync(string resetToken, string newPassword, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> VerifyEmailAsync(Guid userId, string verificationToken, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<Result> ResendVerificationAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<VerificationStatusResult> GetVerificationStatusAsync(string email, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}

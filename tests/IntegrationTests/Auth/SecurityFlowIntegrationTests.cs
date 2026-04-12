using Auth.Application.Commands.ForgotPassword;
using Auth.Application.Commands.Logout;
using Auth.Application.Commands.Login;
using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;
using Users.Application.Queries.GetUserProfile;

namespace IntegrationTests.Auth;

public class SecurityFlowIntegrationTests
{
    [Fact(DisplayName = "PHASE5-SEC-01 Forgot password endpoint validates payload")]
    public async Task ForgotPassword_ShouldReturnBadRequest_WhenPayloadIsRejectedByValidation()
    {
        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ForgotPasswordCommand => Task.CompletedTask,
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/forgot-password", new
        {
            email = "unknown@workhub.com"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "PHASE5-SEC-02 Logout revocation endpoint returns success")]
    public async Task Logout_ShouldReturnOk_WhenTokenRevoked()
    {
        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            LogoutCommand => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "test-token");

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/logout", new
        {
            refreshToken = "refresh-token"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "PHASE5-SEC-03 Login lockout returns validation error")]
    public async Task Login_ShouldReturnBadRequest_WhenAccountLocked()
    {
        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            LoginCommand => Result<LoginResponse>.Failure(
                Error.Validation("Auth.AccountLocked", "Account temporarily locked due to too many failed attempts.")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "locked@workhub.local",
            password = "InvalidPass123"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.AccountLocked");
    }

    [Fact(DisplayName = "PHASE5-SEC-04 Profile IDOR attempt remains forbidden")]
    public async Task GetProfile_ShouldReturnForbidden_ForCrossUserRequest()
    {
        var targetUserId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetUserProfileQuery query when query.UserId == targetUserId
                => Result<UserProfileDto>.Failure(Error.Forbidden("Auth.Forbidden", "Forbidden")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/users/{targetUserId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

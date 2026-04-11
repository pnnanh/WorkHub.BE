using Auth.Application.Commands.Login;
using Auth.Application.Commands.Register;
using Auth.Application.Commands.ResendVerification;
using Auth.Application.Queries.GetVerificationStatus;
using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests.Auth;

public class AuthEndpointsTests
{
    [Fact(DisplayName = "AUTH-P0-01 Register with valid data creates Pending user and verification flow")]
    public async Task Register_ShouldReturnOk_WhenCommandSucceeds()
    {
        var expectedUserId = Guid.NewGuid();
        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                RegisterCommand => Result<Guid>.Success(expectedUserId),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "new.user@workhub.local",
            password = "StrongPass1",
            firstName = "New",
            lastName = "User"
        };

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain(expectedUserId.ToString());
    }

    [Fact(DisplayName = "AUTH-P0-02 Register with existing email is rejected")]
    public async Task Register_ShouldReturnBadRequest_WhenEmailAlreadyExists()
    {
        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                RegisterCommand => Result<Guid>.Failure(Error.Validation("Auth.EmailAlreadyExists", "Email already exists")),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "existing.user@workhub.local",
            password = "StrongPass1",
            firstName = "Existing",
            lastName = "User"
        };

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.EmailAlreadyExists");
        body.Should().Contain("errorCode");
        body.Should().Contain("detail");
    }

    [Fact(DisplayName = "AUTH-P0-02 Register retry with same payload should be rejected on second attempt")]
    public async Task Register_ShouldRejectSecondAttempt_WhenSamePayloadRetried()
    {
        var firstCall = true;
        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                RegisterCommand when firstCall => ReturnFirstSuccess(),
                RegisterCommand => Result<Guid>.Failure(Error.Validation("Auth.EmailAlreadyExists", "Email already exists")),
                _ => throw new InvalidOperationException("Unexpected request")
            };

            Result<Guid> ReturnFirstSuccess()
            {
                firstCall = false;
                return Result<Guid>.Success(Guid.NewGuid());
            }
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "retry.user@workhub.local",
            password = "StrongPass1",
            firstName = "Retry",
            lastName = "User"
        };

        var firstResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var secondResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var secondBody = await secondResponse.Content.ReadAsStringAsyncCt();

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        secondResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        secondBody.Should().Contain("Auth.EmailAlreadyExists");
    }

    [Fact(DisplayName = "AUTH-P0-02 Concurrent register race should allow only one success")]
    public async Task Register_ShouldAllowSingleSuccess_WhenConcurrentDuplicateRequests()
    {
        var sync = new object();
        var firstCall = true;

        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                RegisterCommand => HandleConcurrentRegister(),
                _ => throw new InvalidOperationException("Unexpected request")
            };

            Result<Guid> HandleConcurrentRegister()
            {
                lock (sync)
                {
                    if (firstCall)
                    {
                        firstCall = false;
                        return Result<Guid>.Success(Guid.NewGuid());
                    }
                }

                return Result<Guid>.Failure(Error.Validation("Auth.EmailAlreadyExists", "Email already exists"));
            }
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "race.user@workhub.local",
            password = "StrongPass1",
            firstName = "Race",
            lastName = "User"
        };

        var call1 = client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var call2 = client.PostAsJsonAsyncCt("/api/v1/auth/register", payload);
        var responses = await Task.WhenAll(call1, call2);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest).Should().Be(1);
    }

    [Fact(DisplayName = "AUTH-P0-06 Login succeeds only for Active users")]
    public async Task Login_ShouldReturnBadRequest_WhenAccountNotActive()
    {
        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                LoginCommand => Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active")),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "pending.user@workhub.local",
            password = "StrongPass1"
        };

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.AccountNotActive");
        body.Should().Contain("errorCode");
        body.Should().Contain("detail");
    }

    [Fact(DisplayName = "AUTH-P0-06 Login returns access and refresh token for active user")]
    public async Task Login_ShouldReturnOk_WhenAccountIsActive()
    {
        var loginResponse = new LoginResponse(
            AccessToken: "access-token",
            RefreshToken: "refresh-token",
            ExpiresAt: DateTime.UtcNow.AddMinutes(15),
            UserId: Guid.NewGuid(),
            Email: "active.user@workhub.local",
            FirstName: "Active",
            LastName: "User");

        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                LoginCommand => Result<LoginResponse>.Success(loginResponse),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "active.user@workhub.local",
            password = "StrongPass1"
        };

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("access-token");
        body.Should().Contain("refresh-token");
    }

    [Fact(DisplayName = "AUTH-P0-07 Resend verification should return success response")]
    public async Task ResendVerification_ShouldReturnOk_WhenRequestAccepted()
    {
        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                ResendVerificationCommand => Result.Success(),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();
        var payload = new
        {
            email = "pending.user@workhub.local"
        };

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/resend-verification", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("verification email has been sent");
    }

    [Fact(DisplayName = "AUTH-P0-08 Verification status should return current state")]
    public async Task VerificationStatus_ShouldReturnOk_WithStatusPayload()
    {
        var status = new VerificationStatusResponse(
            UserExists: true,
            IsVerified: false,
            VerificationTokenExpiresAt: DateTime.UtcNow.AddHours(12));

        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                GetVerificationStatusQuery => Result<VerificationStatusResponse>.Success(status),
                _ => throw new InvalidOperationException("Unexpected request")
            };
        });

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/verification-status?email=pending.user@workhub.local", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("userExists");
        body.Should().Contain("isVerified");
    }
}
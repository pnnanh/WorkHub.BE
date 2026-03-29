using Auth.Application.Commands.Login;
using BuildingBlocks.Results;
using Chat.Application.Commands.ReactToMessage;
using FluentAssertions;
using IntegrationTests.Testing;
using Notifications.Application.Commands.MarkAsRead;
using Organization.Application.Commands.TransferOwnership;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Tasks.Application.Commands.AssignTask;
using Tasks.Application.Commands.CreateTask;
using Users.Application.Queries.SearchUsers;

namespace IntegrationTests.Hardening;

public class ApiHardeningTests
{
    [Fact(DisplayName = "AUTHZ-P0-01 Anonymous user should be unauthorized for protected endpoint")]
    public async Task ProtectedEndpoint_ShouldReturnUnauthorized_WhenAnonymous()
    {
        await using var factory = new TestWebApplicationFactory(_ => Result.Success(), authenticate: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsyncCt($"/api/v1/users/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "AUTHZ-P0-02 Role matrix should enforce create-task policy")]
    public async Task CreateTaskPolicy_ShouldFollowRoleMatrix()
    {
        async Task<HttpStatusCode> InvokeForRole(string role)
        {
            await using var factory = new TestWebApplicationFactory(
                request => request is CreateTaskCommand
                    ? Result<Guid>.Success(Guid.NewGuid())
                    : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")),
                authenticate: true,
                role: role,
                bypassAuthorization: false);

            using var client = factory.CreateClient();
            var response = await client.PostAsJsonAsyncCt("/api/v1/tasks", new
            {
                organizationId = Guid.NewGuid(),
                teamId = Guid.NewGuid(),
                title = "Role Matrix Task",
                description = "desc",
                priority = TaskPriority.Medium,
                dueDate = DateTime.UtcNow.AddDays(1)
            });

            return response.StatusCode;
        }

        (await InvokeForRole(Roles.Owner)).Should().Be(HttpStatusCode.Created);
        (await InvokeForRole(Roles.Admin)).Should().Be(HttpStatusCode.Created);
        (await InvokeForRole(Roles.Member)).Should().Be(HttpStatusCode.Created);
        (await InvokeForRole(Roles.Guest)).Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "API-P0-01 Error contract should include error and message fields")]
    public async Task ErrorContract_ShouldIncludeStandardFields_WhenValidationFails()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is LoginCommand
                ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active"))
                : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected request")));

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "pending.user@workhub.local",
            password = "StrongPass1"
        });

        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("errorCode");
        body.Should().Contain("detail");
    }

    [Fact(DisplayName = "API-P0-02 Search endpoint should handle special-character query safely")]
    public async Task SearchEndpoint_ShouldHandleSpecialCharacters()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is SearchUsersQuery
                ? Result<SearchUsersResponse>.Success(new SearchUsersResponse(
                    new List<UserSearchResultDto>(),
                    0,
                    1,
                    20))
                : Result<SearchUsersResponse>.Failure(Error.Validation("Unexpected", "Unexpected query")));

        using var client = factory.CreateClient();
        var query = Uri.EscapeDataString("' OR 1=1; -- <script>alert(1)</script> %_[]");

        var response = await client.GetAsyncCt($"/api/v1/users/search?searchTerm={query}&pageNumber=1&pageSize=20");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "OBS-P0-01 Correlation id should be echoed in response header")]
    public async Task Response_ShouldContainCorrelationIdHeader()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is LoginCommand
                ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active"))
                : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected request")));

        using var client = factory.CreateClient();
        var correlationId = Guid.NewGuid().ToString();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", correlationId);

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "pending.user@workhub.local",
            password = "StrongPass1"
        });

        response.Headers.TryGetValues("X-Correlation-Id", out var values).Should().BeTrue();
        values!.Should().Contain(correlationId);
    }

    [Fact(DisplayName = "SEC-P0-01 Error response should not leak password content")]
    public async Task ErrorResponse_ShouldNotContainPasswordValue()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is LoginCommand
                ? Result<LoginResponse>.Failure(Error.Validation("Auth.InvalidCredentials", "Invalid credentials"))
                : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected request")));

        using var client = factory.CreateClient();
        var password = "SuperSecretPass123!";

        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "test.user@workhub.local",
            password
        });

        var body = await response.Content.ReadAsStringAsyncCt();

        body.Should().NotContain(password);
    }

    [Fact(DisplayName = "CONC-P0-01 Concurrent transfer ownership should allow only one success")]
    public async Task TransferOwnership_ShouldHandleConcurrentRequests()
    {
        var sync = new object();
        var first = true;
        await using var factory = new TestWebApplicationFactory(request =>
        {
            if (request is TransferOwnershipCommand)
            {
                lock (sync)
                {
                    if (first)
                    {
                        first = false;
                        return Result.Success();
                    }
                }

                return Result.Failure(Error.Conflict("Organization.ConcurrentUpdate", "Concurrent update"));
            }

            return Result.Failure(Error.Validation("Unexpected", "Unexpected command"));
        });

        using var client = factory.CreateClient();
        var orgId = Guid.NewGuid();
        var payload = new { newOwnerId = Guid.NewGuid() };

        var call1 = client.PutAsJsonAsyncCt($"/api/v1/organizations/{orgId}/transfer-ownership", payload);
        var call2 = client.PutAsJsonAsyncCt($"/api/v1/organizations/{orgId}/transfer-ownership", payload);
        var responses = await Task.WhenAll(call1, call2);

        responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        responses.Count(r => r.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict).Should().Be(1);
    }

    [Fact(DisplayName = "CONC-P0-02 Concurrent assign task should allow only one success")]
    public async Task AssignTask_ShouldHandleConcurrentRequests()
    {
        var sync = new object();
        var first = true;
        await using var factory = new TestWebApplicationFactory(request =>
        {
            if (request is AssignTaskCommand)
            {
                lock (sync)
                {
                    if (first)
                    {
                        first = false;
                        return Result.Success();
                    }
                }

                return Result.Failure(Error.Conflict("Task.ConcurrentAssign", "Task already assigned"));
            }

            return Result.Failure(Error.Validation("Unexpected", "Unexpected command"));
        });

        using var client = factory.CreateClient();
        var taskId = Guid.NewGuid();
        var payload = new { assigneeId = Guid.NewGuid() };

        var call1 = client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", payload);
        var call2 = client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", payload);
        var responses = await Task.WhenAll(call1, call2);

        responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        responses.Count(r => r.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict).Should().Be(1);
    }

    [Fact(DisplayName = "CONC-P0-03 Concurrent react message should allow only one success")]
    public async Task ReactMessage_ShouldHandleConcurrentRequests()
    {
        var sync = new object();
        var first = true;
        await using var factory = new TestWebApplicationFactory(request =>
        {
            if (request is ReactToMessageCommand)
            {
                lock (sync)
                {
                    if (first)
                    {
                        first = false;
                        return Result.Success();
                    }
                }

                return Result.Failure(Error.Conflict("Chat.ConcurrentReaction", "Reaction already toggled"));
            }

            return Result.Failure(Error.Validation("Unexpected", "Unexpected command"));
        });

        using var client = factory.CreateClient();
        var messageId = Guid.NewGuid();
        var payload = new { reaction = Reaction.ThumbsUp };

        var call1 = client.PostAsJsonAsyncCt($"/api/v1/chat/messages/{messageId}/react", payload);
        var call2 = client.PostAsJsonAsyncCt($"/api/v1/chat/messages/{messageId}/react", payload);
        var responses = await Task.WhenAll(call1, call2);

        responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        responses.Count(r => r.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict).Should().Be(1);
    }

    [Fact(DisplayName = "CONC-P0-04 Concurrent mark-read should allow only one success")]
    public async Task MarkRead_ShouldHandleConcurrentRequests()
    {
        var sync = new object();
        var first = true;
        await using var factory = new TestWebApplicationFactory(request =>
        {
            if (request is MarkAsReadCommand)
            {
                lock (sync)
                {
                    if (first)
                    {
                        first = false;
                        return Result.Success();
                    }
                }

                return Result.Failure(Error.Conflict("Notification.AlreadyRead", "Already read"));
            }

            return Result.Failure(Error.Validation("Unexpected", "Unexpected command"));
        });

        using var client = factory.CreateClient();
        var notificationId = Guid.NewGuid();

        var call1 = client.PutAsyncCt($"/api/v1/notifications/{notificationId}/read", null);
        var call2 = client.PutAsyncCt($"/api/v1/notifications/{notificationId}/read", null);
        var responses = await Task.WhenAll(call1, call2);

        responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).Should().Be(1);
        responses.Count(r => r.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict).Should().Be(1);
    }

    [Fact(DisplayName = "PERF-P0-01 Login endpoint smoke latency should be under threshold")]
    public async Task LoginEndpoint_ShouldRespondUnderThreshold()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is LoginCommand
                ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active"))
                : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected request")));

        using var client = factory.CreateClient();

        var stopwatch = Stopwatch.StartNew();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "pending.user@workhub.local",
            password = "StrongPass1"
        });
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1000);
    }

    [Fact(DisplayName = "PERF-P0-02 Burst login smoke should complete without server errors")]
    public async Task BurstLogin_ShouldCompleteWithoutServerErrors()
    {
        await using var factory = new TestWebApplicationFactory(request =>
            request is LoginCommand
                ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active"))
                : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected request")));

        using var client = factory.CreateClient();

        var calls = Enumerable.Range(0, 20).Select(_ =>
            client.PostAsJsonAsyncCt("/api/v1/auth/login", new
            {
                email = "pending.user@workhub.local",
                password = "StrongPass1"
            }));

        var responses = await Task.WhenAll(calls);

        responses.Should().OnlyContain(r =>
            r.StatusCode == HttpStatusCode.BadRequest ||
            r.StatusCode == HttpStatusCode.TooManyRequests);
    }
}
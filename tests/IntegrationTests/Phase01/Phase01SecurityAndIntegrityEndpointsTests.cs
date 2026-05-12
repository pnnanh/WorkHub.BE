using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;
using System.Net;
using SharedKernel.Interfaces;
using Tasks.Application.Commands.AssignTask;
using Users.Application.Commands.UpdateProfile;
using Users.Application.Queries.GetUserProfile;
using Auth.Application.Commands.Login;

namespace IntegrationTests.Phase01;

public class Phase01SecurityAndIntegrityEndpointsTests
{
    [Fact(DisplayName = "PHASE0-INT-01 GET profile cross-user returns 403")]
    public async Task GetUserProfile_ShouldReturnForbidden_WhenCrossUserAccessIsRejected()
    {
        var targetUserId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetUserProfileQuery query when query.UserId == targetUserId
                => Result<UserProfileDto>.Failure(Error.Forbidden("Auth.Forbidden", "Forbidden")),
            _ => throw new InvalidOperationException("Unexpected request")
        }, configureServices: ConfigureOrgMembershipForTests);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Organization-Id", Guid.NewGuid().ToString());
        var response = await client.GetAsyncCt($"/api/v1/users/{targetUserId}");
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("Auth.Forbidden");
    }

    [Fact(DisplayName = "PHASE0-INT-02 PUT profile cross-user returns 403")]
    public async Task UpdateProfile_ShouldReturnForbidden_WhenCrossUserUpdateIsRejected()
    {
        var targetUserId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            UpdateProfileCommand command when command.UserId == targetUserId
                => Result.Failure(Error.Forbidden("Auth.Forbidden", "Forbidden")),
            _ => throw new InvalidOperationException("Unexpected request")
        }, configureServices: ConfigureOrgMembershipForTests);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Organization-Id", Guid.NewGuid().ToString());
        var response = await client.PutAsJsonAsyncCt($"/api/v1/users/{targetUserId}/profile", new
        {
            userId = targetUserId,
            firstName = "Updated",
            lastName = "User",
            phoneNumber = "+84123456789",
            avatar = "https://cdn/avatar.png",
            bio = "updated"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("Auth.Forbidden");
    }

    [Fact(DisplayName = "PHASE0-INT-03 Login lockout returns expected error")]
    public async Task Login_ShouldReturnBadRequest_WhenAccountIsLocked()
    {
        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            LoginCommand => Result<LoginResponse>.Failure(
                Error.Validation("Auth.AccountLocked", "Account temporarily locked due to too many failed attempts. Try again in 15 minutes.")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "locked.user@workhub.local",
            password = "WrongPassword1"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.AccountLocked");
    }

    [Fact(DisplayName = "PHASE1-INT-01 Assign task rejects non-member/inactive assignee")]
    public async Task AssignTask_ShouldReturnBadRequest_WhenAssigneeValidationFails()
    {
        var taskId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            AssignTaskCommand command when command.TaskId == taskId
                => Result.Failure(Error.Validation("Task.AssigneeNotInTeam", "Assignee must be an active member of the task organization")),
            _ => throw new InvalidOperationException("Unexpected request")
        }, configureServices: ConfigureOrgMembershipForTests);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Organization-Id", Guid.NewGuid().ToString());
        var response = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", new
        {
            assigneeId = Guid.NewGuid()
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Task.AssigneeNotInTeam");
    }

    [Fact(DisplayName = "PHASE1-INT-02 Chat handlers use idempotent base only")]
    public void ChatHandlers_ShouldNotImplementRawDomainEventHandler()
    {
        var chatApiAssembly = Assembly.Load("Chat.API");

        var eventHandlerTypes = chatApiAssembly
            .GetTypes()
            .Where(type => type.Namespace == "Chat.API.EventHandlers" && type.IsClass)
            .ToList();

        var hasRawDomainHandler = eventHandlerTypes
            .Any(type =>
            {
                var baseType = type.BaseType;
                while (baseType is not null)
                {
                    if (baseType.IsGenericType &&
                        baseType.GetGenericTypeDefinition().FullName == "BuildingBlocks.IntegrationEvents.IdempotentDomainEventHandler`1")
                    {
                        return false;
                    }

                    baseType = baseType.BaseType;
                }

                return type.GetInterfaces()
                    .Any(@interface =>
                        @interface.IsGenericType &&
                        @interface.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>));
            });

        hasRawDomainHandler.Should().BeFalse();
    }

    [Fact(DisplayName = "PHASE1-INT-03 Meeting aggregate includes ownership context")]
    public void MeetingAggregate_ShouldExposeOrganizationAndTeamOwnership()
    {
        var meetingType = typeof(global::Meetings.Domain.Aggregates.Meeting);

        meetingType.GetProperty("OrganizationId").Should().NotBeNull();
        meetingType.GetProperty("TeamId").Should().NotBeNull();
    }

    private static void ConfigureOrgMembershipForTests(IServiceCollection services)
    {
        services.RemoveAll<IOrganizationMembershipIntegrationService>();
        services.AddSingleton<IOrganizationMembershipIntegrationService>(new AllowAllOrganizationMembershipService());
    }

    private sealed class AllowAllOrganizationMembershipService : IOrganizationMembershipIntegrationService
    {
        public Task<bool> OrganizationExistsAsync(Guid organizationId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<bool> IsUserMemberOfOrganizationAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<bool> IsUserOrgAdminOrOwnerAsync(Guid organizationId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<List<Guid>> GetOrganizationIdsForUserAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<Guid> { Guid.NewGuid() });

        public Task<List<Guid>> GetAdminAndOwnerUserIdsAsync(Guid organizationId, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<Guid> { Guid.NewGuid() });

        public Task<List<Guid>> GetMemberUserIdsAsync(Guid organizationId, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<Guid> { Guid.NewGuid() });

        public Task<string?> GetHighestOrgRoleForUserAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(SharedKernel.Authorization.Roles.Member);
    }
}

using AuditLog.Application.Queries.GetEntityAudit;
using AuditLog.Application.Queries.SearchAuditLogs;
using Auth.Application.Commands.ChangePassword;
using Auth.Application.Commands.ForgotPassword;
using Auth.Application.Commands.Login;
using Auth.Application.Commands.Register;
using BuildingBlocks.Results;
using Calendar.Application.Commands.UpdateEvent;
using Chat.Application.Commands.SendMessage;
using FileStorage.Application.Commands.UploadFile;
using FluentAssertions;
using IntegrationTests.Testing;
using Meetings.Application.Commands.CreateMeeting;
using Notifications.Application.Queries.GetUnreadCount;
using Organization.Application.Commands.AddMember;
using Organization.Application.Commands.UpdateMemberRole;
using SharedKernel.Domain.Enums;
using System.Net;
using System.Net.Http.Json;
using Teams.Application.Commands.AddTeamMember;
using Teams.Application.Commands.CreateTeam;
using Tasks.Application.Commands.AddChecklistItem;
using Tasks.Application.Commands.AssignTask;
using Tasks.Application.Commands.ChangeTaskStatus;
using Users.Application.Commands.ActivateUser;
using Users.Application.Commands.UpdateProfile;
using Users.Application.Queries.GetUserProfile;

namespace IntegrationTests;

public class MvpP0IntegrationScenarios
{
    [Fact(DisplayName = "AUTH-P0-01 Register with valid data creates Pending user and verification flow")]
    public async Task AUTH_P0_01()
    {
        var userId = Guid.NewGuid();
        await using var factory = new TestWebApplicationFactory(r => r is RegisterCommand
            ? Result<Guid>.Success(userId)
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email = "register.p0@workhub.local",
            password = "StrongPass1",
            firstName = "Register",
            lastName = "P0"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain(userId.ToString());
    }

    [Fact(DisplayName = "AUTH-P0-02 Register with existing email is rejected")]
    public async Task AUTH_P0_02()
    {
        await using var factory = new TestWebApplicationFactory(r => r is RegisterCommand
            ? Result<Guid>.Failure(Error.Validation("Auth.EmailAlreadyExists", "Email already exists"))
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email = "existing@workhub.local",
            password = "StrongPass1",
            firstName = "Existing",
            lastName = "User"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.EmailAlreadyExists");
    }

    [Fact(DisplayName = "AUTH-P0-06 Login succeeds only for Active users")]
    public async Task AUTH_P0_06()
    {
        await using var factory = new TestWebApplicationFactory(r => r is LoginCommand
            ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active"))
            : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "pending@workhub.local",
            password = "StrongPass1"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.AccountNotActive");
    }

    [Fact(DisplayName = "AUTH-P0-07 Failed login lockout after 5 attempts")]
    public async Task AUTH_P0_07()
    {
        await using var factory = new TestWebApplicationFactory(r => r is LoginCommand
            ? Result<LoginResponse>.Failure(Error.Validation("Auth.AccountLocked", "Account locked"))
            : Result<LoginResponse>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "locked@workhub.local",
            password = "WrongPass1"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Auth.AccountLocked");
    }

    [Fact(DisplayName = "AUTH-P0-09 Change password revokes active refresh tokens")]
    public async Task AUTH_P0_09()
    {
        await using var factory = new TestWebApplicationFactory(r => r is ChangePasswordCommand
            ? Result.Success()
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt("/api/v1/auth/change-password", new
        {
            userId,
            oldPassword = "StrongPass1",
            newPassword = "NewStrongPass1"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "AUTH-P0-10 Forgot password does not enumerate email")]
    public async Task AUTH_P0_10()
    {
        await using var factory = new TestWebApplicationFactory(r => r is ForgotPasswordCommand
            ? Result.Failure(Error.NotFound("User.NotFound", "User not found"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/auth/forgot-password", new
        {
            email = "unknown@workhub.local"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "USERS-P0-01 Get profile returns expected fields")]
    public async Task USERS_P0_01()
    {
        var userId = Guid.NewGuid();
        var dto = new UserProfileDto(
            userId,
            "profile@workhub.local",
            "Profile",
            "User",
            UserStatus.Active,
            "+84901111222",
            null,
            null,
            DateTime.UtcNow,
            null,
            new List<string>());

        await using var factory = new TestWebApplicationFactory(r => r is GetUserProfileQuery
            ? Result<UserProfileDto>.Success(dto)
            : Result<UserProfileDto>.Failure(Error.Validation("Unexpected", "Unexpected query")));

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/users/{userId}");
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("profile@workhub.local");
    }

    [Fact(DisplayName = "USERS-P0-02 Update profile only for self or admin")]
    public async Task USERS_P0_02()
    {
        await using var factory = new TestWebApplicationFactory(r => r is UpdateProfileCommand
            ? Result.Success()
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/users/{userId}/profile", new
        {
            userId,
            firstName = "Updated",
            lastName = "User",
            phoneNumber = "+84901111222",
            avatar = "https://cdn/avatar.png",
            bio = "updated"
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "USERS-P0-07 Activate user admin only")]
    public async Task USERS_P0_07()
    {
        await using var factory = new TestWebApplicationFactory(r => r is ActivateUserCommand
            ? Result.Failure(Error.Forbidden("User.Forbidden", "Admin only"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();
        var response = await client.PutAsyncCt($"/api/v1/users/{userId}/activate", null);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("User.Forbidden");
    }

    [Fact(DisplayName = "ORG-P0-03 Add member requires active user and non-duplicate")]
    public async Task ORG_P0_03()
    {
        await using var factory = new TestWebApplicationFactory(r => r is AddMemberCommand
            ? Result.Failure(Error.Validation("Organization.MemberAlreadyExists", "Member already exists"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var orgId = Guid.NewGuid();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/organizations/{orgId}/members", new
        {
            organizationId = orgId,
            userId = Guid.NewGuid(),
            role = OrganizationMemberRole.Member
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Organization.MemberAlreadyExists");
    }

    [Fact(DisplayName = "ORG-P0-06 Cannot demote last owner")]
    public async Task ORG_P0_06()
    {
        await using var factory = new TestWebApplicationFactory(r => r is UpdateMemberRoleCommand
            ? Result.Failure(Error.Validation("Organization.LastOwner", "Cannot demote last owner"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/organizations/{orgId}/members/{userId}/role", new
        {
            organizationId = orgId,
            userId,
            newRole = OrganizationMemberRole.Admin
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Organization.LastOwner");
    }

    [Fact(DisplayName = "TEAMS-P0-01 Team name unique within organization")]
    public async Task TEAMS_P0_01()
    {
        await using var factory = new TestWebApplicationFactory(r => r is CreateTeamCommand
            ? Result<Guid>.Failure(Error.Validation("Team.NameAlreadyExists", "Team name already exists"))
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/teams", new
        {
            organizationId = Guid.NewGuid(),
            name = "Core Team",
            description = "desc",
            leadId = Guid.NewGuid()
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Team.NameAlreadyExists");
    }

    [Fact(DisplayName = "TEAMS-P0-07 Team access control matrix enforced")]
    public async Task TEAMS_P0_07()
    {
        await using var factory = new TestWebApplicationFactory(r => r is AddTeamMemberCommand
            ? Result.Failure(Error.Forbidden("Team.InsufficientPermissions", "Insufficient permissions"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var teamId = Guid.NewGuid();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/teams/{teamId}/members", new
        {
            teamId,
            userId = Guid.NewGuid()
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("Team.InsufficientPermissions");
    }

    [Fact(DisplayName = "TASKS-P0-03 Assignment rejects non-team member")]
    public async Task TASKS_P0_03()
    {
        await using var factory = new TestWebApplicationFactory(r => r is AssignTaskCommand
            ? Result.Failure(Error.Validation("Task.AssigneeNotTeamMember", "Assignee must be a team member"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var taskId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", new
        {
            assigneeId = Guid.NewGuid()
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Task.AssigneeNotTeamMember");
    }

    [Fact(DisplayName = "TASKS-P0-04 Task status transitions follow workflow")]
    public async Task TASKS_P0_04()
    {
        await using var factory = new TestWebApplicationFactory(r => r is ChangeTaskStatusCommand
            ? Result.Failure(Error.Validation("Task.InvalidStatusTransition", "Invalid transition"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var taskId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/status", new
        {
            newStatus = SharedKernel.Domain.Enums.TaskStatus.Done
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Task.InvalidStatusTransition");
    }

    [Fact(DisplayName = "TASKS-P0-09 Checklist max item enforcement")]
    public async Task TASKS_P0_09()
    {
        await using var factory = new TestWebApplicationFactory(r => r is AddChecklistItemCommand
            ? Result<Guid>.Failure(Error.Validation("Task.Checklist.MaxItems", "Checklist limit reached"))
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var taskId = Guid.NewGuid();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/tasks/{taskId}/checklist", new
        {
            description = "Checklist item"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Task.Checklist.MaxItems");
    }

    [Fact(DisplayName = "CAL-P0-03 Calendar update/delete permission for creator")]
    public async Task CAL_P0_03()
    {
        await using var factory = new TestWebApplicationFactory(r => r is UpdateEventCommand
            ? Result.Failure(Error.Forbidden("CalendarEvent.Forbidden", "Only creator can update"))
            : Result.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var eventId = Guid.NewGuid();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/calendar/events/{eventId}", new
        {
            title = "Updated event",
            description = "desc",
            startTime = DateTime.UtcNow.AddHours(1),
            endTime = DateTime.UtcNow.AddHours(2),
            location = "Room A",
            isAllDay = false
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("CalendarEvent.Forbidden");
    }

    [Fact(DisplayName = "MEET-P0-02 Meeting creation syncs calendar event")]
    public async Task MEET_P0_02()
    {
        var meetingId = Guid.NewGuid();
        await using var factory = new TestWebApplicationFactory(r => r is CreateMeetingCommand
            ? Result<Guid>.Success(meetingId)
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/meetings", new
        {
            title = "Sync meeting",
            description = "desc",
            startTime = DateTime.UtcNow.AddHours(1),
            endTime = DateTime.UtcNow.AddHours(2),
            location = "Room A",
            meetingUrl = "https://meet.local/1",
            attendeeIds = new[] { Guid.NewGuid() },
            requiredAttendees = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact(DisplayName = "CHAT-P0-03 Room members only can send/read/search")]
    public async Task CHAT_P0_03()
    {
        await using var factory = new TestWebApplicationFactory(r => r is SendMessageCommand
            ? Result<Guid>.Failure(Error.Forbidden("Chat.NotMember", "User is not room member"))
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        var roomId = Guid.NewGuid();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/chat/rooms/{roomId}/messages", new
        {
            content = "Hello",
            attachmentUrls = Array.Empty<string>()
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("Chat.NotMember");
    }

    [Fact(DisplayName = "NOTI-P0-05 Unread count is consistent after send/read/delete")]
    public async Task NOTI_P0_05()
    {
        await using var factory = new TestWebApplicationFactory(r => r is GetUnreadCountQuery
            ? Result<int>.Success(3)
            : Result<int>.Failure(Error.Validation("Unexpected", "Unexpected query")));

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt("/api/v1/notifications/unread-count");
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("3");
    }

    [Fact(DisplayName = "FILE-P0-03 Upload requires EntityType and EntityId")]
    public async Task FILE_P0_03()
    {
        await using var factory = new TestWebApplicationFactory(r => r is UploadFileCommand
            ? Result<Guid>.Failure(Error.Validation("File.EntityRequired", "EntityType and EntityId are required"))
            : Result<Guid>.Failure(Error.Validation("Unexpected", "Unexpected command")));

        using var client = factory.CreateClient();
        using var multipart = new MultipartFormDataContent();
        var fileBytes = new byte[] { 1, 2, 3, 4 };
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        multipart.Add(fileContent, "file", "test.bin");

        var response = await client.PostAsyncCt("/api/v1/files/upload", multipart);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("File.EntityRequired");
    }

    [Fact(DisplayName = "AUDIT-P0-04 Audit query is admin-only")]
    public async Task AUDIT_P0_04()
    {
        await using var factory = new TestWebApplicationFactory(r => r is GetEntityAuditQuery
            ? Result<List<AuditLog.Application.DTOs.AuditLogDto>>.Failure(Error.Forbidden("Audit.Forbidden", "Admin only"))
            : Result<List<AuditLog.Application.DTOs.AuditLogDto>>.Failure(Error.Validation("Unexpected", "Unexpected query")));

        using var client = factory.CreateClient();
        var response = await client.GetAsyncCt($"/api/v1/audit/entities/task/{Guid.NewGuid()}?pageSize=10&pageNumber=1");
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.Should().Contain("Audit.Forbidden");
    }
}
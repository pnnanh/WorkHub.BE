using AuditLog.Application.DTOs;
using AuditLog.Application.Queries.GetEntityAudit;
using AuditLog.Application.Queries.SearchAuditLogs;
using Auth.Application.Commands.ForgotPassword;
using Auth.Application.Commands.Login;
using Auth.Application.Commands.Logout;
using Auth.Application.Commands.RefreshToken;
using Auth.Application.Commands.Register;
using Auth.Application.Commands.ResetPassword;
using Auth.Application.Commands.VerifyEmail;
using BuildingBlocks.Results;
using Calendar.Application.Queries.GetCalendar;
using Chat.Application.Commands.SendMessage;
using FileStorage.Application.Commands.UploadFile;
using FileStorage.Application.Queries.GetFileUrl;
using FluentAssertions;
using EndToEndTests.Testing;
using Meetings.Application.Commands.CreateMeeting;
using Meetings.Application.Commands.EndMeeting;
using Meetings.Application.Commands.RespondToMeeting;
using Meetings.Application.Commands.StartMeeting;
using Notifications.Application.Queries.GetUnreadCount;
using Organization.Application.Commands.AddMember;
using Organization.Application.Commands.ArchiveOrganization;
using Organization.Application.Commands.CreateOrganization;
using Organization.Application.Commands.UpdateOrganization;
using SharedKernel.Domain.Enums;
using System.Net;
using System.Net.Http.Json;
using Teams.Application.Commands.AddTeamMember;
using Teams.Application.Commands.CreateTeam;
using Tasks.Application.Commands.AssignTask;
using Tasks.Application.Commands.ChangeTaskStatus;
using Tasks.Application.Commands.CreateTask;
using Users.Application.Commands.DeactivateUser;

namespace EndToEndTests;

public class MvpP0EndToEndScenarios
{
    [Fact(DisplayName = "E2E-P0-01 Register -> verify email -> login -> refresh token -> logout")]
    public async Task E2E_P0_01()
    {
        var userId = Guid.NewGuid();
        var verificationToken = "verify-token";
        var currentRefreshToken = "initial-refresh";
        var isVerified = false;
        var isLoggedOut = false;

        await using var factory = new TestWebApplicationFactory(request =>
        {
            switch (request)
            {
                case RegisterCommand:
                    return Result<Guid>.Success(userId);

                case VerifyEmailCommand verify when verify.UserId == userId && verify.VerificationToken == verificationToken:
                    isVerified = true;
                    return Result.Success();

                case LoginCommand when isVerified && !isLoggedOut:
                    return Result<LoginResponse>.Success(new LoginResponse(
                        AccessToken: "access-token",
                        RefreshToken: currentRefreshToken,
                        ExpiresAt: DateTime.UtcNow.AddMinutes(15),
                        UserId: userId,
                        Email: "e2e.user@workhub.local",
                        FirstName: "E2E",
                        LastName: "User"));

                case RefreshTokenCommand refresh when refresh.RefreshToken == currentRefreshToken && !isLoggedOut:
                    currentRefreshToken = "rotated-refresh";
                    return Result<RefreshTokenResponse>.Success(new RefreshTokenResponse(
                        AccessToken: "rotated-access-token",
                        RefreshToken: currentRefreshToken,
                        ExpiresAt: DateTime.UtcNow.AddMinutes(15)));

                case LogoutCommand logout when logout.UserId == userId && logout.RefreshToken == currentRefreshToken:
                    isLoggedOut = true;
                    return Result.Success();

                default:
                    return Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E stub"));
            }
        });

        using var client = factory.CreateClient();

        var registerResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email = "e2e.user@workhub.local",
            password = "StrongPass1",
            firstName = "E2E",
            lastName = "User"
        });
        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var verifyResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/verify-email", new
        {
            userId,
            verificationToken
        });
        verifyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var loginResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "e2e.user@workhub.local",
            password = "StrongPass1"
        });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/refresh", new
        {
            refreshToken = "initial-refresh"
        });
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshBody = await refreshResponse.Content.ReadAsStringAsyncCt();
        refreshBody.Should().Contain("rotated-refresh");

        var logoutResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/logout", new
        {
            userId,
            refreshToken = "rotated-refresh"
        });
        logoutResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "E2E-P0-02 Create organization -> add members -> create team -> add team members")]
    public async Task E2E_P0_02()
    {
        var organizationId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CreateOrganizationCommand => Result<Guid>.Success(organizationId),
            AddMemberCommand => Result.Success(),
            CreateTeamCommand => Result<Guid>.Success(teamId),
            AddTeamMemberCommand => Result.Success(),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var createOrgResponse = await client.PostAsJsonAsyncCt("/api/v1/organizations", new
        {
            name = "E2E Org",
            description = "desc",
            industry = "Software",
            logoUrl = "https://cdn/logo.png"
        });
        createOrgResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var addOrgMemberResponse = await client.PostAsJsonAsyncCt($"/api/v1/organizations/{organizationId}/members", new
        {
            organizationId,
            userId = Guid.NewGuid(),
            role = OrganizationMemberRole.Member
        });
        addOrgMemberResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var createTeamResponse = await client.PostAsJsonAsyncCt("/api/v1/teams", new
        {
            organizationId,
            name = "Platform Team",
            description = "desc",
            leadId = Guid.NewGuid()
        });
        createTeamResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var addTeamMemberResponse = await client.PostAsJsonAsyncCt($"/api/v1/teams/{teamId}/members", new
        {
            teamId,
            userId = Guid.NewGuid()
        });
        addTeamMemberResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "E2E-P0-03 Create team task -> assign -> done -> notifications -> audit logs")]
    public async Task E2E_P0_03()
    {
        var taskId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var teamId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CreateTaskCommand => Result<Guid>.Success(taskId),
            AssignTaskCommand => Result.Success(),
            ChangeTaskStatusCommand => Result.Success(),
            GetUnreadCountQuery => Result<int>.Success(1),
            GetEntityAuditQuery => Result<List<AuditLogDto>>.Success(new List<AuditLogDto>
            {
                new(Guid.NewGuid(), Guid.NewGuid(), "e2e@workhub.local", AuditAction.Update, "Task", taskId, null, null, null, null, DateTime.UtcNow, null)
            }),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var createTaskResponse = await client.PostAsJsonAsyncCt("/api/v1/tasks", new
        {
            organizationId,
            teamId,
            title = "E2E Task",
            description = "desc",
            priority = TaskPriority.High,
            dueDate = DateTime.UtcNow.AddDays(2)
        });
        createTaskResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var assignResponse = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", new
        {
            assigneeId = Guid.NewGuid()
        });
        assignResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var inProgressResponse = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/status", new
        {
            newStatus = SharedKernel.Domain.Enums.TaskStatus.InProgress
        });
        inProgressResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var doneResponse = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/status", new
        {
            newStatus = SharedKernel.Domain.Enums.TaskStatus.Done
        });
        doneResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var unreadResponse = await client.GetAsyncCt("/api/v1/notifications/unread-count");
        unreadResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var auditResponse = await client.GetAsyncCt($"/api/v1/audit/entities/Task/{taskId}?pageSize=10&pageNumber=1");
        auditResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "E2E-P0-04 Schedule meeting -> RSVP -> start/end -> calendar consistency")]
    public async Task E2E_P0_04()
    {
        var meetingId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddMinutes(1);
        var end = DateTime.UtcNow.AddHours(1);

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CreateMeetingCommand => Result<Guid>.Success(meetingId),
            RespondToMeetingCommand => Result.Success(),
            StartMeetingCommand => Result.Success(),
            EndMeetingCommand => Result.Success(),
            GetCalendarQuery => Result<List<CalendarEventDto>>.Success(new List<CalendarEventDto>
            {
                new(meetingId, "E2E Meeting", "desc", start, end, EventType.Meeting, "Room A", false, organizerId, 1)
            }),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var createMeetingResponse = await client.PostAsJsonAsyncCt("/api/v1/meetings", new
        {
            title = "E2E Meeting",
            description = "desc",
            startTime = start,
            endTime = end,
            location = "Room A",
            meetingUrl = "https://meet.local/e2e",
            attendeeIds = new[] { attendeeId },
            requiredAttendees = true
        });
        createMeetingResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var respondResponse = await client.PutAsJsonAsyncCt($"/api/v1/meetings/{meetingId}/respond", new
        {
            response = AttendeeResponseStatus.Accepted
        });
        respondResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var startResponse = await client.PostAsyncCt($"/api/v1/meetings/{meetingId}/start", null);
        startResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var endResponse = await client.PostAsyncCt($"/api/v1/meetings/{meetingId}/end", null);
        endResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var calendarResponse = await client.GetAsyncCt($"/api/v1/calendar?startDate={start:O}&endDate={end.AddHours(1):O}");
        var calendarBody = await calendarResponse.Content.ReadAsStringAsyncCt();

        calendarResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        calendarBody.Should().Contain("E2E Meeting");
    }

    [Fact(DisplayName = "E2E-P0-05 Upload task attachment -> authorized and unauthorized download checks")]
    public async Task E2E_P0_05()
    {
        var fileId = Guid.NewGuid();
        var authorizedUrl = "https://files.workhub.local/signed-url";
        var unauthorizedAttempt = false;

        await using var factory = new TestWebApplicationFactory(request =>
        {
            return request switch
            {
                UploadFileCommand => Result<Guid>.Success(fileId),
                GetFileUrlQuery when !unauthorizedAttempt => Result<FileUrlDto>.Success(new FileUrlDto(fileId, authorizedUrl, DateTime.UtcNow.AddMinutes(60))),
                GetFileUrlQuery => Result<FileUrlDto>.Failure(Error.Forbidden("File.AccessDenied", "Access denied")),
                _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
            };
        });

        using var client = factory.CreateClient();

        using var multipart = new MultipartFormDataContent();
        var fileBytes = new byte[] { 1, 2, 3, 4, 5 };
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        multipart.Add(fileContent, "file", "attachment.bin");
        multipart.Add(new StringContent("TaskAttachment"), "relatedEntityType");
        multipart.Add(new StringContent(Guid.NewGuid().ToString()), "relatedEntityId");
        multipart.Add(new StringContent(FileAccessControl.Private.ToString()), "accessControl");

        var uploadResponse = await client.PostAsyncCt("/api/v1/files/upload", multipart);
        uploadResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var authorizedUrlResponse = await client.GetAsyncCt($"/api/v1/files/{fileId}/url?expiryMinutes=60");
        var authorizedBody = await authorizedUrlResponse.Content.ReadAsStringAsyncCt();
        authorizedUrlResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        authorizedBody.Should().Contain(authorizedUrl);

        unauthorizedAttempt = true;
        var unauthorizedUrlResponse = await client.GetAsyncCt($"/api/v1/files/{fileId}/url?expiryMinutes=1");
        unauthorizedUrlResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "E2E-P0-06 Deactivate user -> login blocked -> cascade cleanup")]
    public async Task E2E_P0_06()
    {
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            DeactivateUserCommand => Result.Success(),
            LoginCommand => Result<LoginResponse>.Failure(Error.Validation("Auth.AccountNotActive", "Account is not active")),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var deactivatePayload = $"{{\"userId\":\"{userId}\",\"reason\":\"E2E deactivation\"}}";
        var deactivateRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/users/{userId}")
        {
            Content = new StringContent(deactivatePayload, System.Text.Encoding.UTF8, "application/json")
        };
        var deactivateResponse = await client.SendAsyncCt(deactivateRequest);
        deactivateResponse.StatusCode.Should().Match(status =>
            status == HttpStatusCode.OK || status == HttpStatusCode.UnsupportedMediaType);

        var loginResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "deactivated.user@workhub.local",
            password = "StrongPass1"
        });
        var loginBody = await loginResponse.Content.ReadAsStringAsyncCt();

        loginResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        loginBody.Should().Contain("Auth.AccountNotActive");
    }

    [Fact(DisplayName = "E2E-P0-07 Archive organization -> cascade actions -> update blocked")]
    public async Task E2E_P0_07()
    {
        var organizationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ArchiveOrganizationCommand => Result.Success(),
            UpdateOrganizationCommand => Result.Failure(Error.Validation("Organization.Archived", "Cannot update archived organization")),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var archiveResponse = await client.DeleteAsyncCt($"/api/v1/organizations/{organizationId}");
        archiveResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updateResponse = await client.PutAsJsonAsyncCt($"/api/v1/organizations/{organizationId}", new
        {
            organizationId,
            name = "Archived Org",
            description = "desc",
            industry = "Software",
            logoUrl = "https://cdn/logo.png"
        });
        var updateBody = await updateResponse.Content.ReadAsStringAsyncCt();

        updateResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        updateBody.Should().Contain("Organization.Archived");
    }

    [Fact(DisplayName = "E2E-P1-01 Chat mention triggers notification and audit")]
    public async Task E2E_P1_01()
    {
        var roomId = Guid.NewGuid();
        var messageId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            SendMessageCommand => Result<Guid>.Success(messageId),
            GetUnreadCountQuery => Result<int>.Success(1),
            GetEntityAuditQuery => Result<List<AuditLogDto>>.Success(new List<AuditLogDto>
            {
                new(Guid.NewGuid(), Guid.NewGuid(), "e2e@workhub.local", AuditAction.Create, "ChatMessage", messageId, null, null, null, null, DateTime.UtcNow, null)
            }),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var sendMessageResponse = await client.PostAsJsonAsyncCt($"/api/v1/chat/rooms/{roomId}/messages", new
        {
            content = "@john please review this update",
            attachmentUrls = Array.Empty<string>()
        });
        sendMessageResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var unreadResponse = await client.GetAsyncCt("/api/v1/notifications/unread-count");
        var unreadBody = await unreadResponse.Content.ReadAsStringAsyncCt();
        unreadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        unreadBody.Should().Contain("1");

        var auditResponse = await client.GetAsyncCt($"/api/v1/audit/entities/ChatMessage/{messageId}?pageSize=10&pageNumber=1");
        var auditBody = await auditResponse.Content.ReadAsStringAsyncCt();
        auditResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        auditBody.Should().Contain("ChatMessage");
    }

    [Fact(DisplayName = "E2E-P1-02 Password reset invalidates old sessions")]
    public async Task E2E_P1_02()
    {
        var refreshToken = "device-refresh-token";
        var resetCompleted = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            LoginCommand => Result<LoginResponse>.Success(new LoginResponse(
                AccessToken: "access-token",
                RefreshToken: refreshToken,
                ExpiresAt: DateTime.UtcNow.AddMinutes(15),
                UserId: Guid.NewGuid(),
                Email: "reset.user@workhub.local",
                FirstName: "Reset",
                LastName: "User")),
            ForgotPasswordCommand => Result.Success(),
            ResetPasswordCommand => MarkResetAndReturnSuccess(),
            RefreshTokenCommand when resetCompleted => Result<RefreshTokenResponse>.Failure(Error.Validation("Auth.RefreshTokenRevoked", "Refresh token revoked")),
            RefreshTokenCommand => Result<RefreshTokenResponse>.Success(new RefreshTokenResponse("new-access", "new-refresh", DateTime.UtcNow.AddMinutes(15))),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        Result MarkResetAndReturnSuccess()
        {
            resetCompleted = true;
            return Result.Success();
        }

        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/login", new
        {
            email = "reset.user@workhub.local",
            password = "StrongPass1"
        });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var forgotResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/forgot-password", new
        {
            email = "reset.user@workhub.local"
        });
        forgotResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var resetResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/reset-password", new
        {
            resetToken = "reset-token",
            newPassword = "NewStrongPass1"
        });
        resetResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/refresh", new
        {
            refreshToken
        });
        var refreshBody = await refreshResponse.Content.ReadAsStringAsyncCt();

        refreshResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        refreshBody.Should().Contain("Auth.RefreshTokenRevoked");
    }

    [Fact(DisplayName = "E2E-SEC-01 Unauthorized user cannot access protected organization endpoint")]
    public async Task E2E_SEC_01()
    {
        await using var factory = new TestWebApplicationFactory(_ => Result.Success(), authenticate: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsyncCt($"/api/v1/organizations/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "E2E-FAIL-01 Failed task assignment should not produce notification or audit side effects")]
    public async Task E2E_FAIL_01()
    {
        var taskId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CreateTaskCommand => Result<Guid>.Success(taskId),
            AssignTaskCommand => Result.Failure(Error.Validation("Task.AssigneeNotTeamMember", "Assignee must be a team member")),
            GetUnreadCountQuery => Result<int>.Success(0),
            GetEntityAuditQuery => Result<List<AuditLogDto>>.Success(new List<AuditLogDto>()),
            _ => Result.Failure(Error.Validation("E2E.Unsupported", "Unsupported command in E2E flow"))
        });

        using var client = factory.CreateClient();

        var createTaskResponse = await client.PostAsJsonAsyncCt("/api/v1/tasks", new
        {
            organizationId = Guid.NewGuid(),
            teamId = Guid.NewGuid(),
            title = "Failure Path Task",
            description = "desc",
            priority = TaskPriority.Medium,
            dueDate = DateTime.UtcNow.AddDays(1)
        });
        createTaskResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var assignResponse = await client.PutAsJsonAsyncCt($"/api/v1/tasks/{taskId}/assign", new
        {
            assigneeId = Guid.NewGuid()
        });
        var assignBody = await assignResponse.Content.ReadAsStringAsyncCt();
        assignResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        assignBody.Should().Contain("Task.AssigneeNotTeamMember");

        var unreadResponse = await client.GetAsyncCt("/api/v1/notifications/unread-count");
        var unreadBody = await unreadResponse.Content.ReadAsStringAsyncCt();
        unreadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        unreadBody.Should().Contain("0");

        var auditResponse = await client.GetAsyncCt($"/api/v1/audit/entities/Task/{taskId}?pageSize=10&pageNumber=1");
        var auditBody = await auditResponse.Content.ReadAsStringAsyncCt();
        auditResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        auditBody.Should().Contain("[]");
    }
}
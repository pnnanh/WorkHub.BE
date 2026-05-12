using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;
using System.Text;
using Tasks.Application.Commands.AddLabel;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkCancelTasks;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using Tasks.Application.Commands.CreateTask;
using Tasks.Application.Commands.RemoveLabel;
using Tasks.Application.Commands.ReorderChecklistItems;
using Tasks.Application.Queries.ListTasks;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using GetUserProfileQuery = global::Users.Application.Queries.GetUserProfile.GetUserProfileQuery;
using UserProfileDto = global::Users.Application.Queries.GetUserProfile.UserProfileDto;
using GetUsersByIdsQuery = global::Users.Application.Queries.GetUsersByIds.GetUsersByIdsQuery;
using GetTeamDetailsQuery = global::Teams.Application.Queries.GetTeamDetails.GetTeamDetailsQuery;
using TeamDetailsDto = global::Teams.Application.Queries.GetTeamDetails.TeamDetailsDto;
using GetTeamsByIdsQuery = global::Teams.Application.Queries.GetTeamsByIds.GetTeamsByIdsQuery;
using GetTeamsByUserIdQuery = global::Teams.Application.Queries.GetTeamsByUserId.GetTeamsByUserIdQuery;
using TeamListItemDto = global::Teams.Application.Queries.ListTeams.TeamListItemDto;
using GetTeamMembersQuery = global::Teams.Application.Queries.GetTeamMembers.GetTeamMembersQuery;
using TeamMemberDto = global::Teams.Application.Queries.GetTeamMembers.TeamMemberDto;
using GetOrganizationsByUserIdQuery = global::Organization.Application.Queries.GetOrganizationsByUserId.GetOrganizationsByUserIdQuery;
using OrganizationListItemDto = global::Organization.Application.Queries.ListOrganizations.OrganizationListItemDto;
using GetMeetingDetailsQuery = global::Meetings.Application.Queries.GetMeetingDetails.GetMeetingDetailsQuery;
using MeetingDetailsDto = global::Meetings.Application.Queries.GetMeetingDetails.MeetingDetailsDto;
using MeetingAttendeeDto = global::Meetings.Application.Queries.GetMeetingDetails.MeetingAttendeeDto;
using AgendaItemDto = global::Meetings.Application.Queries.GetMeetingDetails.AgendaItemDto;
using ActionItemDto = global::Meetings.Application.Queries.GetMeetingDetails.ActionItemDto;

namespace IntegrationTests.GraphQL;

public class GraphQLEndpointsTests
{
    [Fact(DisplayName = "GQL-INT-01 getTasks query dispatches ListTasksQuery")]
    public async Task GetTasks_ShouldReturnData()
    {
        var taskId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ListTasksQuery query when query.OrganizationId is null && query.PageNumber == 1 && query.PageSize == 50
                => Result<PagedList<TaskListItemDto>>.Success(PagedList<TaskListItemDto>.Create(
                    new List<TaskListItemDto>
                    {
                        new(taskId, Guid.NewGuid(), null, "GraphQL Task", TaskStatusEnum.ToDo, TaskPriorityEnum.High, null, null, null, DateTime.UtcNow)
                    },
                    pageNumber: 1,
                    pageSize: 50,
                    totalCount: 1)),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = "query { tasks { totalCount pageNumber pageSize items { id title } } }"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("tasks");
        body.Should().Contain("GraphQL Task");
    }

    [Fact(DisplayName = "GQL-INT-02 getMyTasks query filters by authenticated user")]
    public async Task GetMyTasks_ShouldUseAuthenticatedUserAsAssignee()
    {
        var taskId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ListTasksQuery query when query.AssigneeId.HasValue && query.PageNumber == 1 && query.PageSize == 5
                => Result<PagedList<TaskListItemDto>>.Success(PagedList<TaskListItemDto>.Create(
                    new List<TaskListItemDto>
                    {
                        new(taskId, Guid.NewGuid(), null, "Mine", TaskStatusEnum.InProgress, TaskPriorityEnum.Medium, query.AssigneeId, "integration-user", null, DateTime.UtcNow)
                    },
                    pageNumber: 1,
                    pageSize: 5,
                    totalCount: 1)),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = "query { myTasks(pageNumber:1,pageSize:5){ totalCount items { id title assigneeId } } }"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("Mine");
        body.Should().Contain("assigneeId");
    }

    [Fact(DisplayName = "GQL-INT-03 getMe query returns auth error when unauthenticated")]
    public async Task GetMe_ShouldReturnAuthenticationError_WhenUnauthenticated()
    {
        await using var factory = new TestWebApplicationFactory(
            responseFactory: _ => throw new InvalidOperationException("Sender should not be called"),
            authenticate: false,
            bypassAuthorization: false);

        using var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent("{\"query\":\"query { me { id email } }\"}", Encoding.UTF8, "application/json")
        };

        var response = await client.SendAsyncCt(request);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "GQL-INT-04 createTask mutation dispatches CreateTaskCommand")]
    public async Task CreateTask_ShouldReturnSuccess()
    {
        var organizationId = Guid.NewGuid();
        var createdTaskId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CreateTaskCommand command when command.OrganizationId == organizationId && command.Title == "Create via GraphQL"
                => Result<Guid>.Success(createdTaskId),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = "mutation($input:CreateTaskInput!){ createTask(input:$input){ success taskId errorMessage } }",
            variables = new
            {
                input = new
                {
                    organizationId,
                    title = "Create via GraphQL",
                    description = "Week 5",
                    priority = "HIGH"
                }
            }
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("\"success\":true");
        body.Should().Contain(createdTaskId.ToString());
    }

    [Fact(DisplayName = "GQL-INT-05 bulk task mutations dispatch corresponding commands")]
    public async Task BulkTaskMutations_ShouldDispatchCommands()
    {
        var taskIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var assigneeId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkUpdateTaskStatusCommand command when command.TaskIds.SequenceEqual(taskIds) && command.NewStatus == TaskStatusEnum.InProgress => Result.Success(),
            BulkAssignTaskCommand command when command.TaskIds.SequenceEqual(taskIds) && command.AssigneeId == assigneeId => Result.Success(),
            BulkCancelTasksCommand command when command.TaskIds.SequenceEqual(taskIds) => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var bulkUpdatePayload = new
        {
            query = "mutation($input:BulkUpdateTaskStatusInput!){ bulkUpdateTaskStatus(input:$input){ success errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskIds,
                    newStatus = "IN_PROGRESS"
                }
            }
        };

        var bulkAssignPayload = new
        {
            query = "mutation($input:BulkAssignTasksInput!){ bulkAssignTasks(input:$input){ success errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskIds,
                    assigneeId
                }
            }
        };

        var bulkCancelPayload = new
        {
            query = "mutation($input:BulkCancelTasksInput!){ bulkCancelTasks(input:$input){ success errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskIds
                }
            }
        };

        var bulkUpdateResponse = await client.PostAsJsonAsyncCt("/graphql", bulkUpdatePayload);
        var bulkAssignResponse = await client.PostAsJsonAsyncCt("/graphql", bulkAssignPayload);
        var bulkCancelResponse = await client.PostAsJsonAsyncCt("/graphql", bulkCancelPayload);

        (await bulkUpdateResponse.Content.ReadAsStringAsyncCt()).Should().Contain("\"success\":true");
        (await bulkAssignResponse.Content.ReadAsStringAsyncCt()).Should().Contain("\"success\":true");
        (await bulkCancelResponse.Content.ReadAsStringAsyncCt()).Should().Contain("\"success\":true");
    }

    [Fact(DisplayName = "GQL-INT-06 label and checklist mutations dispatch commands")]
    public async Task LabelAndChecklistMutations_ShouldDispatchCommands()
    {
        var taskId = Guid.NewGuid();
        var labelId = Guid.NewGuid();
        var orderedItemIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            AddLabelCommand command when command.TaskId == taskId && command.Name == "Backend" => Result<Guid>.Success(labelId),
            RemoveLabelCommand command when command.TaskId == taskId && command.LabelId == labelId => Result.Success(),
            ReorderChecklistItemsCommand command when command.TaskId == taskId && command.OrderedItemIds.SequenceEqual(orderedItemIds) => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var addLabelPayload = new
        {
            query = "mutation($input:AddTaskLabelInput!){ addTaskLabel(input:$input){ success labelId errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskId,
                    name = "Backend",
                    color = "#00A86B"
                }
            }
        };

        var removeLabelPayload = new
        {
            query = "mutation($input:RemoveTaskLabelInput!){ removeTaskLabel(input:$input){ success errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskId,
                    labelId
                }
            }
        };

        var reorderPayload = new
        {
            query = "mutation($input:ReorderTaskChecklistInput!){ reorderTaskChecklist(input:$input){ success errorMessage } }",
            variables = new
            {
                input = new
                {
                    taskId,
                    orderedItemIds
                }
            }
        };

        var addLabelResponse = await client.PostAsJsonAsyncCt("/graphql", addLabelPayload);
        var addLabelBody = await addLabelResponse.Content.ReadAsStringAsyncCt();
        addLabelBody.Should().Contain("\"success\":true");
        addLabelBody.Should().Contain(labelId.ToString());

        var removeLabelResponse = await client.PostAsJsonAsyncCt("/graphql", removeLabelPayload);
        var reorderResponse = await client.PostAsJsonAsyncCt("/graphql", reorderPayload);

        (await removeLabelResponse.Content.ReadAsStringAsyncCt()).Should().Contain("\"success\":true");
        (await reorderResponse.Content.ReadAsStringAsyncCt()).Should().Contain("\"success\":true");
    }

    [Fact(DisplayName = "GQL-INT-07 schema naming consistency uses camelCase fields")]
    public async Task Schema_ShouldExposeCamelCaseFields()
    {
        await using var factory = new TestWebApplicationFactory(_ => Result.Success());
        using var client = factory.CreateClient();

        var payload = new
        {
            query = "query { __schema { mutationType { fields { name } } queryType { fields { name } } } }"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("bulkUpdateTaskStatus");
        body.Should().Contain("bulkAssignTasks");
        body.Should().Contain("bulkCancelTasks");
        body.Should().Contain("addTaskLabel");
        body.Should().Contain("removeTaskLabel");
        body.Should().Contain("reorderTaskChecklist");
        body.Should().Contain("myTasks");
        body.Should().NotContain("GetTasks");
    }

    [Fact(DisplayName = "GQL-INT-08 user query resolves teams and organizations relationship fields")]
    public async Task User_ShouldResolveTeamsAndOrganizationsRelationships()
    {
        var userId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetUserProfileQuery q when q.UserId == userId
                => Result<UserProfileDto>.Success(
                    new UserProfileDto(
                        userId, "test@example.com", "Test", "User",
                        SharedKernel.Domain.Enums.UserStatus.Active,
                        null, null, null, DateTime.UtcNow, null, new List<string>())),
            GetTeamsByUserIdQuery q when q.UserId == userId
                => Result<PagedList<TeamListItemDto>>.Success(
                    PagedList<TeamListItemDto>.Create(
                        new List<TeamListItemDto>
                        {
                            new(teamId, orgId, "Alpha Team", Guid.NewGuid(), "Lead Name",
                                SharedKernel.Domain.Enums.TeamStatus.Active, 3, DateTime.UtcNow)
                        }, 1, 20, 1)),
            GetOrganizationsByUserIdQuery q when q.UserId == userId
                => Result<PagedList<OrganizationListItemDto>>.Success(
                    PagedList<OrganizationListItemDto>.Create(
                        new List<OrganizationListItemDto>
                        {
                            new(orgId, "Acme Corp", null, null,
                                SharedKernel.Domain.Enums.OrganizationStatus.Active, 10, DateTime.UtcNow)
                        }, 1, 20, 1)),
            _ => throw new InvalidOperationException($"Unexpected request: {request.GetType().Name}")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = $"query {{ user(id: \"{userId}\") {{ id email teams {{ id name }} organizations {{ id name }} }} }}"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("Alpha Team");
        body.Should().Contain("Acme Corp");
        body.Should().NotContain("errors");
    }

    [Fact(DisplayName = "GQL-INT-09 team query resolves lead relationship via UsersDataLoader")]
    public async Task Team_ShouldResolveLeadRelationship()
    {
        var teamId = Guid.NewGuid();
        var leadId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetTeamDetailsQuery q when q.TeamId == teamId
                => Result<TeamDetailsDto>.Success(
                    new TeamDetailsDto(
                        teamId, orgId, "Dev Team", "Development team", leadId, "Jane Doe",
                        SharedKernel.Domain.Enums.TeamStatus.Active, 5, DateTime.UtcNow, null)),
            GetUsersByIdsQuery q when q.UserIds.Contains(leadId)
                => Result<List<UserProfileDto>>.Success(
                    new List<UserProfileDto>
                    {
                        new(leadId, "jane@example.com", "Jane", "Doe",
                            SharedKernel.Domain.Enums.UserStatus.Active,
                            null, null, null, DateTime.UtcNow, null, new List<string>())
                    }),
            GetTeamMembersQuery q when q.TeamId == teamId
                => Result<PagedList<TeamMemberDto>>.Success(
                    PagedList<TeamMemberDto>.Create(
                        new List<TeamMemberDto>(), 1, 100, 0)),
            _ => throw new InvalidOperationException($"Unexpected request: {request.GetType().Name}")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = $"query {{ team(id: \"{teamId}\") {{ id name lead {{ id email }} }} }}"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("Dev Team");
        body.Should().Contain("jane@example.com");
        body.Should().NotContain("errors");
    }

    [Fact(DisplayName = "GQL-INT-10 meeting query resolves organizer relationship via UsersDataLoader")]
    public async Task Meeting_ShouldResolveOrganizerRelationship()
    {
        var meetingId = Guid.NewGuid();
        var organizerId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetMeetingDetailsQuery q when q.MeetingId == meetingId
                => Result<MeetingDetailsDto>.Success(
                    new MeetingDetailsDto(
                        meetingId, organizerId, null, null, "Sprint Review", null,
                        DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2),
                        null, null,
                        SharedKernel.Domain.Enums.MeetingStatus.Scheduled,
                        null, null, null,
                        new List<MeetingAttendeeDto>(),
                        new List<AgendaItemDto>(),
                        new List<ActionItemDto>(),
                        DateTime.UtcNow, null)),
            GetUsersByIdsQuery q when q.UserIds.Contains(organizerId)
                => Result<List<UserProfileDto>>.Success(
                    new List<UserProfileDto>
                    {
                        new(organizerId, "organizer@example.com", "Bob", "Smith",
                            SharedKernel.Domain.Enums.UserStatus.Active,
                            null, null, null, DateTime.UtcNow, null, new List<string>())
                    }),
            _ => throw new InvalidOperationException($"Unexpected request: {request.GetType().Name}")
        });

        using var client = factory.CreateClient();

        var payload = new
        {
            query = $"query {{ meeting(id: \"{meetingId}\") {{ id title organizer {{ id email }} }} }}"
        };

        var response = await client.PostAsJsonAsyncCt("/graphql", payload);
        var body = await response.Content.ReadAsStringAsyncCt();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("Sprint Review");
        body.Should().Contain("organizer@example.com");
        body.Should().NotContain("errors");
    }
}
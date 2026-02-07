using HotChocolate;
using HotChocolate.Types;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;
using Users.Application.Queries.GetUserProfile;
using WebApi.GraphQL.DataLoaders;

namespace WebApi.GraphQL.Types;

/// <summary>
/// GraphQL type for Task
/// Provides cross-module data resolution (assignee, team, etc.)
/// </summary>
public class TaskType : ObjectType<TaskListItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<TaskListItemDto> descriptor)
    {
        descriptor.Name("Task");
        descriptor.Description("A task in the system");

        // ID field
        descriptor
            .Field(t => t.Id)
            .Type<NonNullType<UuidType>>()
            .Description("Unique identifier for the task");

        // Basic fields
        descriptor
            .Field(t => t.Title)
            .Type<NonNullType<StringType>>()
            .Description("Task title");

        descriptor
            .Field(t => t.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TaskStatus>>>()
            .Description("Current status of the task");

        descriptor
            .Field(t => t.Priority)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TaskPriority>>>()
            .Description("Task priority");

        descriptor
            .Field(t => t.DueDate)
            .Type<DateTimeType>()
            .Description("Due date for the task");

        descriptor
            .Field(t => t.CreatedAt)
            .Type<NonNullType<DateTimeType>>()
            .Description("When the task was created");

        // Assignee name from DTO
        descriptor
            .Field(t => t.AssigneeName)
            .Type<StringType>()
            .Description("Name of assigned user");

        // Organization ID
        descriptor
            .Field(t => t.OrganizationId)
            .Type<NonNullType<UuidType>>()
            .Description("Organization this task belongs to");

        // Team ID
        descriptor
            .Field(t => t.TeamId)
            .Type<UuidType>()
            .Description("Team this task is assigned to");

        // Assignee relationship via DataLoader (prevents N+1)
        descriptor
            .Field("assignee")
            .Type<UserType>()
            .ResolveWith<Resolvers>(r => r.GetAssignee(default!, default!))
            .Description("User assigned to this task");
    }

    private class Resolvers
    {
        public async Task<UserProfileDto?> GetAssignee(
            [Parent] TaskListItemDto task,
            UsersDataLoader dataLoader)
        {
            if (task.AssigneeId == null)
                return null;

            return await dataLoader.LoadAsync(task.AssigneeId.Value);
        }
    }


}

/// <summary>
/// GraphQL type for Task search results
/// </summary>
public class TaskSearchResultType : ObjectType<TaskSearchResultDto>
{
    protected override void Configure(IObjectTypeDescriptor<TaskSearchResultDto> descriptor)
    {
        descriptor.Name("TaskSearchResult");
        descriptor.Description("Search result for a task");

        descriptor
            .Field(t => t.Id)
            .Type<NonNullType<UuidType>>();

        descriptor
            .Field(t => t.Title)
            .Type<NonNullType<StringType>>();

        descriptor
            .Field(t => t.Description)
            .Type<StringType>();

        descriptor
            .Field(t => t.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TaskStatus>>>();

        descriptor
            .Field(t => t.Priority)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TaskPriority>>>();
    }
}


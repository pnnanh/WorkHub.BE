using HotChocolate;
using HotChocolate.Types;
using BuildingBlocks.Cqrs;
using SharedKernel.Interfaces;
using Tasks.Application.Commands.AddLabel;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkCancelTasks;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using Tasks.Application.Commands.CreateTask;
using Tasks.Application.Commands.RemoveLabel;
using Tasks.Application.Commands.ReorderChecklistItems;
using Users.Application.Commands.UpdateProfile;
using Teams.Application.Commands.CreateTeam;
using Meetings.Application.Commands.CreateMeeting;
using WebApi.GraphQL;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace WebApi.GraphQL.Mutations;

/// <summary>
/// Root mutation type for WorkHub GraphQL API
/// Defines all available write operations
/// </summary>
public class Mutation
{
    /// <summary>
    /// Create a new task
    /// </summary>
    public async Task<TaskMutationResult> CreateTask(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        CreateTaskInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new CreateTaskCommand(
            input.OrganizationId,
            input.TeamId,
            input.Title,
            input.Description,
            input.Priority,
            input.DueDate);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return new TaskMutationResult
            {
                Success = false,
                ErrorMessage = result.Error.Message
            };
        }

        return new TaskMutationResult
        {
            Success = true,
            TaskId = result.Value
        };
    }

    /// <summary>
    /// Bulk update task status.
    /// </summary>
    public async Task<MutationResult> BulkUpdateTaskStatus(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        BulkUpdateTaskStatusInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new BulkUpdateTaskStatusCommand(input.TaskIds, input.NewStatus);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? MutationResult.Failed(result.Error.Message)
            : MutationResult.Succeeded();
    }

    /// <summary>
    /// Bulk assign tasks.
    /// </summary>
    public async Task<MutationResult> BulkAssignTasks(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        BulkAssignTasksInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new BulkAssignTaskCommand(input.TaskIds, input.AssigneeId);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? MutationResult.Failed(result.Error.Message)
            : MutationResult.Succeeded();
    }

    /// <summary>
    /// Bulk cancel tasks.
    /// </summary>
    public async Task<MutationResult> BulkCancelTasks(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        BulkCancelTasksInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new BulkCancelTasksCommand(input.TaskIds);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? MutationResult.Failed(result.Error.Message)
            : MutationResult.Succeeded();
    }

    /// <summary>
    /// Add a label to a task.
    /// </summary>
    public async Task<TaskLabelMutationResult> AddTaskLabel(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        AddTaskLabelInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new AddLabelCommand(input.TaskId, input.Name, input.Color);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? TaskLabelMutationResult.Failed(result.Error.Message)
            : TaskLabelMutationResult.Succeeded(result.Value);
    }

    /// <summary>
    /// Remove a label from a task.
    /// </summary>
    public async Task<MutationResult> RemoveTaskLabel(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        RemoveTaskLabelInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new RemoveLabelCommand(input.TaskId, input.LabelId);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? MutationResult.Failed(result.Error.Message)
            : MutationResult.Succeeded();
    }

    /// <summary>
    /// Reorder checklist items for a task.
    /// </summary>
    public async Task<MutationResult> ReorderTaskChecklist(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        ReorderTaskChecklistInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new ReorderChecklistItemsCommand(input.TaskId, input.OrderedItemIds);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure
            ? MutationResult.Failed(result.Error.Message)
            : MutationResult.Succeeded();
    }

    // ============================================
    // USERS MUTATIONS
    // ============================================

    /// <summary>
    /// Update user profile
    /// </summary>
    public async Task<UserMutationResult> UpdateProfile(
        [Service] IRequestSender sender,
        [Service] SharedKernel.Interfaces.ICurrentUserService currentUser,
        UpdateProfileInput input,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new UpdateProfileCommand(
            userId,
            input.FirstName,
            input.LastName,
            input.PhoneNumber,
            input.Avatar,
            input.Bio);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return new UserMutationResult
            {
                Success = false,
                ErrorMessage = result.Error.Message
            };
        }

        return new UserMutationResult
        {
            Success = true,
            UserId = userId
        };
    }

    // ============================================
    // TEAMS MUTATIONS
    // ============================================

    /// <summary>
    /// Create a new team
    /// </summary>
    public async Task<TeamMutationResult> CreateTeam(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        CreateTeamInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new CreateTeamCommand(
            input.OrganizationId,
            input.Name,
            input.Description);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return new TeamMutationResult
            {
                Success = false,
                ErrorMessage = result.Error.Message
            };
        }

        return new TeamMutationResult
        {
            Success = true,
            TeamId = result.Value
        };
    }

    // ============================================
    // MEETINGS MUTATIONS
    // ============================================

    /// <summary>
    /// Create a new meeting
    /// </summary>
    public async Task<MeetingMutationResult> CreateMeeting(
        [Service] IRequestSender sender,
        [Service] ICurrentUserService currentUser,
        CreateMeetingInput input,
        CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw GraphQLResultExtensions.AuthenticationRequired();

        var command = new CreateMeetingCommand(
            input.Title,
            input.Description,
            input.StartTime,
            input.EndTime,
            input.OrganizationId,
            input.TeamId,
            input.Location,
            input.MeetingUrl,
            input.AttendeeIds,
            input.RequiredAttendees);

        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return new MeetingMutationResult
            {
                Success = false,
                ErrorMessage = result.Error.Message
            };
        }

        return new MeetingMutationResult
        {
            Success = true,
            MeetingId = result.Value
        };
    }
}

/// <summary>
/// Input type for creating a task
/// </summary>
public class CreateTaskInput
{
    public Guid OrganizationId { get; set; }
    public Guid? TeamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskPriorityEnum Priority { get; set; }
    public DateTime? DueDate { get; set; }
}

/// <summary>
/// Result type for task mutations
/// </summary>
public class TaskMutationResult
{
    public bool Success { get; set; }
    public Guid? TaskId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class MutationResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }

    public static MutationResult Succeeded() => new() { Success = true };

    public static MutationResult Failed(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };
}

public class TaskLabelMutationResult
{
    public bool Success { get; set; }
    public Guid? LabelId { get; set; }
    public string? ErrorMessage { get; set; }

    public static TaskLabelMutationResult Succeeded(Guid labelId) => new()
    {
        Success = true,
        LabelId = labelId
    };

    public static TaskLabelMutationResult Failed(string errorMessage) => new()
    {
        Success = false,
        ErrorMessage = errorMessage
    };
}

public class BulkUpdateTaskStatusInput
{
    public List<Guid> TaskIds { get; set; } = new();
    public TaskStatusEnum NewStatus { get; set; }
}

public class BulkAssignTasksInput
{
    public List<Guid> TaskIds { get; set; } = new();
    public Guid AssigneeId { get; set; }
}

public class BulkCancelTasksInput
{
    public List<Guid> TaskIds { get; set; } = new();
}

public class AddTaskLabelInput
{
    public Guid TaskId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }
}

public class RemoveTaskLabelInput
{
    public Guid TaskId { get; set; }
    public Guid LabelId { get; set; }
}

public class ReorderTaskChecklistInput
{
    public Guid TaskId { get; set; }
    public List<Guid> OrderedItemIds { get; set; } = new();
}

// ============================================
// USERS INPUT/RESULT TYPES
// ============================================

public class UpdateProfileInput
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Avatar { get; set; }
    public string? Bio { get; set; }
}

public class UserMutationResult
{
    public bool Success { get; set; }
    public Guid? UserId { get; set; }
    public string? ErrorMessage { get; set; }
}

// ============================================
// TEAMS INPUT/RESULT TYPES
// ============================================

public class CreateTeamInput
{
    public Guid OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class TeamMutationResult
{
    public bool Success { get; set; }
    public Guid? TeamId { get; set; }
    public string? ErrorMessage { get; set; }
}

// ============================================
// MEETINGS INPUT/RESULT TYPES
// ============================================

public class CreateMeetingInput
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public Guid? OrganizationId { get; set; }
    public Guid? TeamId { get; set; }
    public string? Location { get; set; }
    public string? MeetingUrl { get; set; }
    public List<Guid>? AttendeeIds { get; set; }
    public bool RequiredAttendees { get; set; }
}

public class MeetingMutationResult
{
    public bool Success { get; set; }
    public Guid? MeetingId { get; set; }
    public string? ErrorMessage { get; set; }
}



using HotChocolate;
using HotChocolate.Types;
using BuildingBlocks.Cqrs;
using Tasks.Application.Commands.CreateTask;
using Users.Application.Commands.UpdateProfile;
using Teams.Application.Commands.CreateTeam;
using Meetings.Application.Commands.CreateMeeting;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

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
        CreateTaskInput input,
        CancellationToken cancellationToken)
    {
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
            ?? throw new GraphQLException("User not authenticated");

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
        CreateTeamInput input,
        CancellationToken cancellationToken)
    {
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
        CreateMeetingInput input,
        CancellationToken cancellationToken)
    {
        var command = new CreateMeetingCommand(
            input.Title,
            input.Description,
            input.StartTime,
            input.EndTime,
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



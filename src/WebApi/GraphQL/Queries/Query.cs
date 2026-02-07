using HotChocolate;
using HotChocolate.Types;
using MediatR;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;
using Users.Application.Queries.GetUserProfile;
using Teams.Application.Queries.GetTeamDetails;
using Meetings.Application.Queries.GetMeetingDetails;
using Meetings.Application.Queries.GetUpcomingMeetings;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace WebApi.GraphQL.Queries;

/// <summary>
/// Root query type for WorkHub GraphQL API
/// Defines all available read operations
/// </summary>
public class Query
{
    /// <summary>
    /// Get paginated list of tasks with optional filters
    /// </summary>
    public async Task<PagedTasksResult> GetTasks(
        [Service] IMediator mediator,
        Guid? organizationId = null,
        Guid? teamId = null,
        TaskStatusEnum? status = null,
        TaskPriorityEnum? priority = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = new ListTasksQuery
        {
            OrganizationId = organizationId,
            TeamId = teamId,
            Status = status,
            Priority = priority,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return new PagedTasksResult
        {
            Items = result.Value.Items.ToList(),
            TotalCount = result.Value.TotalCount,
            PageNumber = result.Value.PageNumber,
            PageSize = result.Value.PageSize
        };
    }

    /// <summary>
    /// Get user's assigned tasks
    /// </summary>
    public async Task<PagedTasksResult> GetMyTasks(
        [Service] IMediator mediator,
        [Service] SharedKernel.Interfaces.ICurrentUserService currentUser,
        TaskStatusEnum? status = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new GraphQLException("User not authenticated");

        var query = new ListTasksQuery
        {
            Status = status,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return new PagedTasksResult
        {
            Items = result.Value.Items.ToList(),
            TotalCount = result.Value.TotalCount,
            PageNumber = result.Value.PageNumber,
            PageSize = result.Value.PageSize
        };
    }

    /// <summary>
    /// Search tasks with full-text search
    /// </summary>
    public async Task<SearchTasksResult> SearchTasks(
        [Service] IMediator mediator,
        Guid organizationId,
        string? searchTerm = null,
        Guid? teamId = null,
        Guid? assigneeId = null,
        TaskStatusEnum? status = null,
        TaskPriorityEnum? priority = null,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = new SearchTasksQuery(
            organizationId,
            teamId,
            assigneeId,
            status,
            priority,
            null, // startDate
            null, // endDate
            searchTerm,
            pageNumber,
            pageSize);

        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return new SearchTasksResult
        {
            Tasks = result.Value.Tasks.ToList(),
            TotalCount = result.Value.TotalCount
        };
    }

    // ============================================
    // USERS QUERIES
    // ============================================

    /// <summary>
    /// Get user profile by ID
    /// </summary>
    public async Task<UserProfileDto?> GetUser(
        [Service] IMediator mediator,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUserProfileQuery(id);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return result.Value;
    }

    /// <summary>
    /// Get current authenticated user profile
    /// </summary>
    public async Task<UserProfileDto?> GetMe(
        [Service] IMediator mediator,
        [Service] SharedKernel.Interfaces.ICurrentUserService currentUser,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new GraphQLException("User not authenticated");

        var query = new GetUserProfileQuery(userId);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return result.Value;
    }

    // ============================================
    // TEAMS QUERIES
    // ============================================

    /// <summary>
    /// Get team details by ID
    /// </summary>
    public async Task<TeamDetailsDto?> GetTeam(
        [Service] IMediator mediator,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTeamDetailsQuery(id);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return result.Value;
    }

    // ============================================
    // MEETINGS QUERIES
    // ============================================

    /// <summary>
    /// Get meeting details by ID
    /// </summary>
    public async Task<MeetingDetailsDto?> GetMeeting(
        [Service] IMediator mediator,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMeetingDetailsQuery(id);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return result.Value;
    }

    /// <summary>
    /// Get upcoming meetings for a user
    /// </summary>
    public async Task<List<UpcomingMeetingDto>> GetUpcomingMeetings(
        [Service] IMediator mediator,
        [Service] SharedKernel.Interfaces.ICurrentUserService currentUser,
        Guid organizationId,
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId
            ?? throw new GraphQLException("User not authenticated");

        var query = new GetUpcomingMeetingsQuery(organizationId, userId, days);
        var result = await mediator.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            throw new GraphQLException(result.Error.Message);
        }

        return result.Value;
    }
}

/// <summary>
/// Result type for paginated tasks
/// </summary>
public class PagedTasksResult
{
    public List<TaskListItemDto> Items { get; init; } = new();
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

/// <summary>
/// Result type for task search
/// </summary>
public class SearchTasksResult
{
    public List<TaskSearchResultDto> Tasks { get; init; } = new();
    public int TotalCount { get; init; }
}


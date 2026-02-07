using BuildingBlocks.Pagination;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;

namespace Tasks.Application.ReadStores;

/// <summary>
/// Read store for task-related queries (consolidated interface)
/// </summary>
public interface ITasksReadStore
{
    System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetTasksAsync(
        Guid? organizationId,
        Guid? teamId,
        TaskStatusEnum? status,
        TaskPriorityEnum? priority,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<PagedList<TaskListItemDto>> GetUserTasksAsync(
        Guid userId,
        TaskStatusEnum? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<PagedList<TaskCommentDto>> GetCommentsAsync(
        Guid taskId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task<SearchTasksResponse> SearchTasksAsync(
        SearchTasksQuery query,
        CancellationToken cancellationToken);

    System.Threading.Tasks.Task<List<OverdueTaskDto>> GetOverdueTasksAsync(
        Guid organizationId,
        Guid? teamId,
        Guid? assigneeId,
        CancellationToken cancellationToken);

            System.Threading.Tasks.Task<TaskStatisticsDto> GetTaskStatisticsAsync(
                Guid organizationId,
                Guid? teamId,
                CancellationToken cancellationToken);

            /// <summary>
            /// Get tasks by IDs for DataLoader batch loading
            /// </summary>
            System.Threading.Tasks.Task<IReadOnlyList<TaskListItemDto>> GetTasksByIdsAsync(
                IReadOnlyList<Guid> taskIds,
                CancellationToken cancellationToken = default);
        }

public record OverdueTaskDto(
    Guid Id,
    string Title,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    int DaysOverdue
);

public record TaskStatisticsDto(
    int TotalTasks,
    int TodoTasks,
    int InProgressTasks,
    int DoneTasks,
    int CancelledTasks,
    int OverdueTasks,
    Dictionary<string, int> TasksByPriority
);

using Tasks.Application.Queries.SearchTasks;

namespace Tasks.Application.ReadStores;

public interface ITaskReadStore
{
    Task<SearchTasksResponse> SearchTasksAsync(SearchTasksQuery query, CancellationToken cancellationToken);
    Task<List<OverdueTaskDto>> GetOverdueTasksAsync(Guid organizationId, Guid? teamId, Guid? assigneeId, CancellationToken cancellationToken);
    Task<TaskStatisticsDto> GetTaskStatisticsAsync(Guid organizationId, Guid? teamId, CancellationToken cancellationToken);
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

using BuildingBlocks.Pagination;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.ListTasks;

namespace Tasks.Application.ReadStores;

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
}

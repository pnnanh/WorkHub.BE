using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.API.Requests;

public sealed record BulkUpdateTaskStatusRequest(List<Guid> TaskIds, TaskStatusEnum NewStatus);

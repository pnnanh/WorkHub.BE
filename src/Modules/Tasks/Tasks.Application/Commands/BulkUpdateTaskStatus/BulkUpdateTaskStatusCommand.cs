using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.Application.Commands.BulkUpdateTaskStatus;

public sealed record BulkUpdateTaskStatusCommand(
    List<Guid> TaskIds,
    TaskStatusEnum NewStatus) : ICommand<Result>;

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.Application.Commands.ChangeTaskStatus;

public sealed record ChangeTaskStatusCommand(
    Guid TaskId,
    TaskStatusEnum NewStatus) : ICommand<Result>;

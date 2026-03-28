using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Commands.UpdateTask;

public sealed record UpdateTaskCommand(
    Guid TaskId,
    string Title,
    string? Description,
    TaskPriorityEnum Priority,
    DateTime? DueDate) : ICommand<Result>;

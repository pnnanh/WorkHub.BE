using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.Application.Commands.CreateTask;

public sealed record CreateTaskCommand(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriorityEnum Priority,
    DateTime? DueDate,
    Guid? AssigneeId = null) : ICommand<Result<Guid>>, IRequiresOrganizationContext;

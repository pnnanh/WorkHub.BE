using BuildingBlocks.Domain;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace Tasks.Domain.Events;

public sealed record TaskStatusChangedDomainEvent(
    Guid TaskId,
    TaskStatusEnum OldStatus,
    TaskStatusEnum NewStatus,
    Guid ChangedById) : DomainEvent;

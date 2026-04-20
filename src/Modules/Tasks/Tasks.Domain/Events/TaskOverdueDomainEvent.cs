using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

/// <summary>
/// Raised when a task passes its due date without being completed or cancelled.
/// </summary>
public sealed record TaskOverdueDomainEvent(
    Guid TaskId,
    Guid OrganizationId,
    Guid? AssigneeId,
    DateTime DueDate) : DomainEvent;

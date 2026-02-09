using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskReminderSetDomainEvent(
    Guid TaskId,
    DateTime ReminderAt,
    Guid RequestingUserId) : DomainEvent;



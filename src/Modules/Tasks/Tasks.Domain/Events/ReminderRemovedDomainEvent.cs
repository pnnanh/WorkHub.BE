using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskReminderRemovedDomainEvent(
    Guid TaskId,
    Guid RequestingUserId) : DomainEvent;



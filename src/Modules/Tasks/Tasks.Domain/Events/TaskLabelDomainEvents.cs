using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskLabelAddedDomainEvent(
    Guid TaskId,
    Guid LabelId,
    string Name) : DomainEvent;

public sealed record TaskLabelRemovedDomainEvent(
    Guid TaskId,
    Guid LabelId) : DomainEvent;

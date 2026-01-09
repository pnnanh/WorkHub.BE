using BuildingBlocks.Domain;

namespace Tasks.Domain.Events;

public sealed record TaskCreatedDomainEvent(
    Guid TaskId,
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    Guid CreatorId) : DomainEvent;

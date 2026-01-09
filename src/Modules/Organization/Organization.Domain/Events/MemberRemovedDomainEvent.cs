using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record MemberRemovedDomainEvent(
    Guid OrganizationId,
    Guid UserId) : DomainEvent;

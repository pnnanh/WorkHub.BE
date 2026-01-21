using BuildingBlocks.Domain;

namespace Organization.Domain.Events;

public sealed record OwnershipTransferredDomainEvent(
    Guid OrganizationId,
    Guid PreviousOwnerId,
    Guid NewOwnerId) : DomainEvent;

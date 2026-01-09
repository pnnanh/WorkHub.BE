using BuildingBlocks.Domain;

namespace Teams.Domain.Events;

public sealed record TeamLeadTransferredDomainEvent(
    Guid TeamId,
    Guid OldLeadId,
    Guid NewLeadId) : DomainEvent;

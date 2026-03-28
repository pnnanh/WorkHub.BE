using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record TaskCreatedIntegrationEvent(
    Guid TaskId,
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    Guid CreatorId) : DomainEvent;

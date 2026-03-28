using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record MeetingUpdatedIntegrationEvent(
    Guid MeetingId,
    string Title,
    DateTime StartTime,
    DateTime EndTime) : DomainEvent;

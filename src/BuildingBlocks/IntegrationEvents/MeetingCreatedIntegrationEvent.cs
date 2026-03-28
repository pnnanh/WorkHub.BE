using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record MeetingCreatedIntegrationEvent(
    Guid MeetingId,
    Guid OrganizerId,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    List<Guid> AttendeeIds) : DomainEvent;

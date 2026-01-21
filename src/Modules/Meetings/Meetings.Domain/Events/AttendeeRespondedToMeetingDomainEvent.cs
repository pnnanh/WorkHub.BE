using BuildingBlocks.Domain;
using SharedKernel.Domain.Enums;

namespace Meetings.Domain.Events;

public sealed record AttendeeRespondedToMeetingDomainEvent(
    Guid MeetingId,
    Guid UserId,
    AttendeeResponseStatus ResponseStatus) : DomainEvent;

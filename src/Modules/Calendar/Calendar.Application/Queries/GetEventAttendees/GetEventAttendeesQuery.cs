using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Queries.GetEventAttendees;

public sealed record GetEventAttendeesQuery(
    Guid CalendarEventId) : IQuery<Result<List<EventAttendeeDto>>>;

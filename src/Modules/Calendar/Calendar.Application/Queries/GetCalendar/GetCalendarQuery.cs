using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Queries.GetCalendar;

public sealed record GetCalendarQuery(
    DateTime StartDate,
    DateTime EndDate) : IQuery<Result<List<CalendarEventDto>>>;

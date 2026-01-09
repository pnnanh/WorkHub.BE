using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Queries.GetCalendar;

public sealed record GetCalendarQuery(
    DateTime StartDate,
    DateTime EndDate) : IQuery<Result<List<CalendarEventDto>>>;

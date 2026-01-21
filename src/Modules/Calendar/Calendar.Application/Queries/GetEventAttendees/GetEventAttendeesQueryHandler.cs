using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;

namespace Calendar.Application.Queries.GetEventAttendees;

internal sealed class GetEventAttendeesQueryHandler : IQueryHandler<GetEventAttendeesQuery, Result<List<EventAttendeeDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;

    public GetEventAttendeesQueryHandler(ICalendarEventRepository calendarEventRepository)
    {
        _calendarEventRepository = calendarEventRepository;
    }

    public async Task<Result<List<EventAttendeeDto>>> Handle(
        GetEventAttendeesQuery request,
        CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.CalendarEventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result<List<EventAttendeeDto>>.Failure(
                Error.NotFound("CalendarEvent.NotFound", "Calendar event not found"));

        var attendeesDto = calendarEvent.Attendees
            .Select(a => new EventAttendeeDto(
                a.Id,
                a.UserId,
                null, // TODO: Load user name from Users module if needed
                a.ResponseStatus,
                a.RespondedAt))
            .ToList();

        return Result<List<EventAttendeeDto>>.Success(attendeesDto);
    }
}

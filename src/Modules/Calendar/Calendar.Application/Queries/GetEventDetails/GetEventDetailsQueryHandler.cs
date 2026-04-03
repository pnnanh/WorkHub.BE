using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;

namespace Calendar.Application.Queries.GetEventDetails;

internal sealed class GetEventDetailsQueryHandler
    : IQueryHandler<GetEventDetailsQuery, Result<CalendarEventDetailsDto>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;

    public GetEventDetailsQueryHandler(ICalendarEventRepository calendarEventRepository)
    {
        _calendarEventRepository = calendarEventRepository;
    }

    public async Task<Result<CalendarEventDetailsDto>> Handle(
        GetEventDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
        {
            return Result<CalendarEventDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));
        }

        var attendeeDtos = calendarEvent.Attendees.Select(a => new EventAttendeeDto(
            a.UserId,
            a.ResponseStatus,
            a.AddedAt,
            a.RespondedAt)).ToList();

        var dto = new CalendarEventDetailsDto(
            calendarEvent.Id.Value,
            calendarEvent.Title.Value,
            calendarEvent.Description,
            calendarEvent.TimeRange.StartTime,
            calendarEvent.TimeRange.EndTime,
            calendarEvent.EventType,
            calendarEvent.Location,
            calendarEvent.IsAllDay,
            calendarEvent.CreatorId,
            attendeeDtos,
            calendarEvent.CreatedAt,
            calendarEvent.UpdatedAt);

        return Result<CalendarEventDetailsDto>.Success(dto);
    }
}

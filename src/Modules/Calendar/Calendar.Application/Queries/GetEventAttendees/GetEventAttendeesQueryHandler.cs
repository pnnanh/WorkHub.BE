using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Application.ReadStores;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;

namespace Calendar.Application.Queries.GetEventAttendees;

internal sealed class GetEventAttendeesQueryHandler : IQueryHandler<GetEventAttendeesQuery, Result<List<EventAttendeeDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUserReadStore _calendarUserReadStore;

    public GetEventAttendeesQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUserReadStore calendarUserReadStore)
    {
        _calendarEventRepository = calendarEventRepository;
        _calendarUserReadStore = calendarUserReadStore;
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
                Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        var userIds = calendarEvent.Attendees.Select(a => a.UserId).ToList();
        var userNames = await _calendarUserReadStore.GetUserNamesByIdsAsync(userIds, cancellationToken);

        var attendeesDto = calendarEvent.Attendees
            .Select(a => new EventAttendeeDto(
                a.Id,
                a.UserId,
                userNames.GetValueOrDefault(a.UserId),
                a.ResponseStatus,
                a.RespondedAt))
            .ToList();

        return Result<List<EventAttendeeDto>>.Success(attendeesDto);
    }
}



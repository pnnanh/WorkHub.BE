using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using Users.Application.ReadStores;

namespace Calendar.Application.Queries.GetEventAttendees;

internal sealed class GetEventAttendeesQueryHandler : IQueryHandler<GetEventAttendeesQuery, Result<List<EventAttendeeDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly IUsersReadStore _usersReadStore;

    public GetEventAttendeesQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        IUsersReadStore usersReadStore)
    {
        _calendarEventRepository = calendarEventRepository;
        _usersReadStore = usersReadStore;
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

        // Get user IDs from attendees
        var userIds = calendarEvent.Attendees.Select(a => a.UserId).ToList();

        // Load user names from Users module
        var userNames = await _usersReadStore.GetUserNamesByIdsAsync(userIds, cancellationToken);

        // Map attendees to DTOs with user names
        var attendeesDto = calendarEvent.Attendees
            .Select(a => new EventAttendeeDto(
                a.Id,
                a.UserId,
                userNames.GetValueOrDefault(a.UserId), // Get user name or null if not found
                a.ResponseStatus,
                a.RespondedAt))
            .ToList();

        return Result<List<EventAttendeeDto>>.Success(attendeesDto);
    }
}


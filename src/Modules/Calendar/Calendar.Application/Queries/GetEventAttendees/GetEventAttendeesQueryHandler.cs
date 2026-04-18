using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Application.ReadStores;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Queries.GetEventAttendees;

internal sealed class GetEventAttendeesQueryHandler : IQueryHandler<GetEventAttendeesQuery, Result<List<EventAttendeeDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUserReadStore _calendarUserReadStore;
    private readonly ICurrentUserService _currentUserService;

    public GetEventAttendeesQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUserReadStore calendarUserReadStore,
        ICurrentUserService currentUserService)
    {
        _calendarEventRepository = calendarEventRepository;
        _calendarUserReadStore = calendarUserReadStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<EventAttendeeDto>>> Handle(
        GetEventAttendeesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<EventAttendeeDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.CalendarEventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result<List<EventAttendeeDto>>.Failure(
                Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        if (calendarEvent.CreatorId != currentUserId &&
            !calendarEvent.Attendees.Any(a => a.UserId == currentUserId))
        {
            return Result<List<EventAttendeeDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You are not authorized to view this event"));
        }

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



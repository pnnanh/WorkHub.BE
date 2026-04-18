using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Queries.GetEventDetails;

internal sealed class GetEventDetailsQueryHandler
    : IQueryHandler<GetEventDetailsQuery, Result<CalendarEventDetailsDto>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetEventDetailsQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<CalendarEventDetailsDto>> Handle(
        GetEventDetailsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<CalendarEventDetailsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
        {
            return Result<CalendarEventDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));
        }

        if (calendarEvent.CreatorId != currentUserId &&
            !calendarEvent.Attendees.Any(a => a.UserId == currentUserId))
        {
            return Result<CalendarEventDetailsDto>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You are not authorized to view this event"));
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

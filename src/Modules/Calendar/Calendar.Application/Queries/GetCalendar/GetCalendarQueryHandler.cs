using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Calendar.Application.Queries.GetCalendar;

internal sealed class GetCalendarQueryHandler
    : IQueryHandler<GetCalendarQuery, Result<List<CalendarEventDto>>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetCalendarQueryHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<CalendarEventDto>>> Handle(
        GetCalendarQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<List<CalendarEventDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Validate date range (max 3 months)
        if ((request.EndDate - request.StartDate).TotalDays > 90)
        {
            return Result<List<CalendarEventDto>>.Failure(
                Error.Validation(ErrorCodes.CalendarDateRangeTooLarge, "Date range cannot exceed 3 months"));
        }

        var events = await _calendarEventRepository.GetByUserIdAsync(
            currentUserId,
            request.StartDate,
            request.EndDate,
            cancellationToken);

        var eventDtos = events.Select(e => new CalendarEventDto(
            e.Id.Value,
            e.Title.Value,
            e.Description,
            e.TimeRange.StartTime,
            e.TimeRange.EndTime,
            e.EventType,
            e.Location,
            e.IsAllDay,
            e.CreatorId,
            e.Attendees.Count)).ToList();

        return Result<List<CalendarEventDto>>.Success(eventDtos);
    }
}

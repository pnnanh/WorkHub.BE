using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Application.Commands.CreateEvent;

internal sealed class CreateEventCommandHandler : ICommandHandler<CreateEventCommand, Result<Guid>>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;
    private readonly IOrganizationContext _organizationContext;

    public CreateEventCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICurrentUserService currentUserService,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService,
        IOrganizationContext organizationContext)
    {
        _calendarEventRepository = calendarEventRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
        _organizationContext = organizationContext;
    }

    public async Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        // Check for overlapping events
        var timeRange = DateTimeRange.Create(request.StartTime, request.EndTime, _dateTimeProvider.UtcNow);
        if (timeRange.IsFailure)
            return Result<Guid>.Failure(timeRange.Error);

        await using var scheduleLock = await _userScheduleLockService.TryAcquireAsync(
            currentUserId,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        if (scheduleLock is null)
        {
            return Result<Guid>.Failure(
                Error.Conflict(ErrorCodes.GeneralConflict, "A scheduling operation is already in progress for this user"));
        }

        var hasOverlap = await _calendarEventRepository.HasOverlapAsync(
            currentUserId,
            timeRange.Value,
            null,
            cancellationToken);

        if (hasOverlap)
        {
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Event overlaps with an existing event"));
        }

        var hasMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
            currentUserId,
            request.StartTime,
            request.EndTime,
            null,
            cancellationToken);

        if (hasMeetingOverlap)
        {
            return Result<Guid>.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Event overlaps with an existing meeting"));
        }

        if (request.AttendeeIds is { Count: > 0 })
        {
            foreach (var attendeeId in request.AttendeeIds.Distinct())
            {
                if (attendeeId == currentUserId)
                    continue;

                var attendeeCalendarOverlap = await _calendarEventRepository.HasOverlapAsync(
                    attendeeId,
                    timeRange.Value,
                    null,
                    cancellationToken);

                if (attendeeCalendarOverlap)
                {
                    return Result<Guid>.Failure(
                        Error.Validation(
                            ErrorCodes.CalendarEventOverlap,
                            $"Event overlaps with an existing calendar event for attendee {attendeeId}"));
                }

                var attendeeMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
                    attendeeId,
                    request.StartTime,
                    request.EndTime,
                    null,
                    cancellationToken);

                if (attendeeMeetingOverlap)
                {
                    return Result<Guid>.Failure(
                        Error.Validation(
                            ErrorCodes.CalendarEventOverlap,
                            $"Event overlaps with an existing meeting for attendee {attendeeId}"));
                }
            }
        }

        var parameters = new CreateCalendarEventParams(
            CreatorId: currentUserId,
            OrganizationId: _organizationContext.OrganizationId ?? Guid.Empty,
            Title: request.Title,
            StartTime: request.StartTime,
            EndTime: request.EndTime,
            EventType: request.EventType,
            Description: request.Description,
            Location: request.Location,
            IsAllDay: request.IsAllDay,
            AttendeeIds: request.AttendeeIds,
            TimeZoneId: request.TimeZoneId,
            Recurrence: request.Recurrence);

        var eventResult = CalendarEventAggregate.Create(parameters, _dateTimeProvider.UtcNow);

        if (eventResult.IsFailure)
            return Result<Guid>.Failure(eventResult.Error);

        await _calendarEventRepository.AddAsync(eventResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(eventResult.Value.Id.Value);
    }
}

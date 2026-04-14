using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.UpdateEvent;

internal sealed class UpdateEventCommandHandler : ICommandHandler<UpdateEventCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;

    public UpdateEventCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
    }

    public async Task<Result> Handle(UpdateEventCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        await using var scheduleLock = await _userScheduleLockService.TryAcquireAsync(
            calendarEvent.CreatorId,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        if (scheduleLock is null)
        {
            return Result.Failure(
                Error.Conflict(ErrorCodes.GeneralConflict, "A scheduling operation is already in progress for this user"));
        }

        // Check for overlaps with updated time
        var timeRange = Calendar.Domain.ValueObjects.DateTimeRange.Create(request.StartTime, request.EndTime, _dateTimeProvider.UtcNow);
        if (timeRange.IsFailure)
            return timeRange.Error;

        var hasOverlap = await _calendarEventRepository.HasOverlapAsync(
            calendarEvent.CreatorId,
            timeRange.Value,
            request.EventId,
            cancellationToken);

        if (hasOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Updated event overlaps with an existing event"));
        }

        var hasMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
            calendarEvent.CreatorId,
            request.StartTime,
            request.EndTime,
            null,
            cancellationToken);

        if (hasMeetingOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Updated event overlaps with an existing meeting"));
        }

        var attendeeIds = calendarEvent.Attendees
            .Select(attendee => attendee.UserId)
            .Distinct();

        foreach (var attendeeId in attendeeIds)
        {
            var attendeeCalendarOverlap = await _calendarEventRepository.HasOverlapAsync(
                attendeeId,
                timeRange.Value,
                request.EventId,
                cancellationToken);

            if (attendeeCalendarOverlap)
            {
                return Result.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Updated event overlaps with an existing calendar event for attendee {attendeeId}"));
            }

            var attendeeMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
                attendeeId,
                request.StartTime,
                request.EndTime,
                null,
                cancellationToken);

            if (attendeeMeetingOverlap)
            {
                return Result.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Updated event overlaps with an existing meeting for attendee {attendeeId}"));
            }
        }

        var updateResult = calendarEvent.Update(
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.IsAllDay,
            _dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
            return updateResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

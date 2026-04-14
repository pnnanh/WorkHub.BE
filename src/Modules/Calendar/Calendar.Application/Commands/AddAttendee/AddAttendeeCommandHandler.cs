using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Calendar.Application.Commands.AddAttendee;

internal sealed class AddAttendeeCommandHandler : ICommandHandler<AddAttendeeCommand, Result>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly ICalendarScheduleIntegrationService _calendarScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;

    public AddAttendeeCommandHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        ICalendarScheduleIntegrationService calendarScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _calendarScheduleIntegrationService = calendarScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
    }

    public async Task<Result> Handle(AddAttendeeCommand request, CancellationToken cancellationToken)
    {
        var calendarEvent = await _calendarEventRepository.GetByIdAsync(
            CalendarEventId.From(request.EventId),
            cancellationToken);

        if (calendarEvent is null)
            return Result.Failure(Error.NotFound(ErrorCodes.CalendarEventNotFound, "Calendar event not found"));

        await using var scheduleLock = await _userScheduleLockService.TryAcquireAsync(
            request.UserId,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        if (scheduleLock is null)
        {
            return Result.Failure(
                Error.Conflict(ErrorCodes.GeneralConflict, "A scheduling operation is already in progress for this attendee"));
        }

        var hasMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
            request.UserId,
            calendarEvent.TimeRange.StartTime,
            calendarEvent.TimeRange.EndTime,
            null,
            cancellationToken);

        if (hasMeetingOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Attendee has an overlapping meeting"));
        }

        var hasCalendarOverlap = await _calendarScheduleIntegrationService.HasOverlapAsync(
            request.UserId,
            calendarEvent.TimeRange.StartTime,
            calendarEvent.TimeRange.EndTime,
            request.EventId,
            cancellationToken);

        if (hasCalendarOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Attendee has an overlapping calendar event"));
        }

        var addResult = calendarEvent.AddAttendee(request.UserId, _dateTimeProvider.UtcNow);
        if (addResult.IsFailure)
            return addResult;

        await _calendarEventRepository.UpdateAsync(calendarEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

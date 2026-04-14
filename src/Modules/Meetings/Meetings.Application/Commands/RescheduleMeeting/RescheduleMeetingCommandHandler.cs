using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.RescheduleMeeting;

internal sealed class RescheduleMeetingCommandHandler : ICommandHandler<RescheduleMeetingCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICalendarScheduleIntegrationService _calendarScheduleIntegrationService;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;

    public RescheduleMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ICalendarScheduleIntegrationService calendarScheduleIntegrationService,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _calendarScheduleIntegrationService = calendarScheduleIntegrationService;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
    }

    public async Task<Result> Handle(RescheduleMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        await using var scheduleLock = await _userScheduleLockService.TryAcquireAsync(
            meeting.OrganizerId,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        if (scheduleLock is null)
        {
            return Result.Failure(
                Error.Conflict(ErrorCodes.GeneralConflict, "A scheduling operation is already in progress for this user"));
        }

        var participantIds = meeting.Attendees
            .Select(attendee => attendee.UserId)
            .Append(meeting.OrganizerId)
            .Distinct();

        foreach (var participantId in participantIds)
        {
            var hasMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
                participantId,
                request.NewStartTime,
                request.NewEndTime,
                request.MeetingId,
                cancellationToken);

            if (hasMeetingOverlap)
            {
                var participantLabel = participantId == meeting.OrganizerId
                    ? "organizer"
                    : $"attendee {participantId}";

                return Result.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Rescheduled time overlaps with an existing meeting for {participantLabel}"));
            }

            var hasCalendarOverlap = await _calendarScheduleIntegrationService.HasOverlapAsync(
                participantId,
                request.NewStartTime,
                request.NewEndTime,
                null,
                cancellationToken);

            if (hasCalendarOverlap)
            {
                var participantLabel = participantId == meeting.OrganizerId
                    ? "organizer"
                    : $"attendee {participantId}";

                return Result.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Rescheduled time overlaps with an existing calendar event for {participantLabel}"));
            }
        }

        var rescheduleResult = meeting.Reschedule(request.NewStartTime, request.NewEndTime, _dateTimeProvider.UtcNow);
        if (rescheduleResult.IsFailure)
            return rescheduleResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

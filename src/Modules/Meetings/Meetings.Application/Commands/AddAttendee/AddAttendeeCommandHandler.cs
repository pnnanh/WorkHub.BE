using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Commands.AddAttendee;

internal sealed class AddAttendeeCommandHandler : ICommandHandler<AddAttendeeCommand, Result>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly ICalendarScheduleIntegrationService _calendarScheduleIntegrationService;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;

    public AddAttendeeCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IMeetingsUnitOfWork unitOfWork,
        ICalendarScheduleIntegrationService calendarScheduleIntegrationService,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _calendarScheduleIntegrationService = calendarScheduleIntegrationService;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
    }

    public async Task<Result> Handle(AddAttendeeCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result.Failure(Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        if (meeting.OrganizerId != currentUserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.MeetingNotOrganizer, "Only organizer can add attendees"));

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
            meeting.StartTime,
            meeting.EndTime,
            request.MeetingId,
            cancellationToken);

        if (hasMeetingOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Attendee has an overlapping meeting"));
        }

        var hasCalendarOverlap = await _calendarScheduleIntegrationService.HasOverlapAsync(
            request.UserId,
            meeting.StartTime,
            meeting.EndTime,
            null,
            cancellationToken);

        if (hasCalendarOverlap)
        {
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventOverlap, "Attendee has an overlapping calendar event"));
        }

        var addResult = meeting.AddAttendee(request.UserId, request.IsRequired);
        if (addResult.IsFailure)
            return addResult;

        await _meetingRepository.UpdateAsync(meeting, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Repositories;
using Meetings.Domain.ValueObjects;
using SharedKernel.Application;
using SharedKernel.Interfaces;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Application.Commands.CreateMeeting;

internal sealed class CreateMeetingCommandHandler : ICommandHandler<CreateMeetingCommand, Result<Guid>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;
    private readonly IMeetingsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICalendarScheduleIntegrationService _calendarScheduleIntegrationService;
    private readonly IMeetingScheduleIntegrationService _meetingScheduleIntegrationService;
    private readonly IUserScheduleLockService _userScheduleLockService;
    private readonly IOrganizationContext _organizationContext;

    public CreateMeetingCommandHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IUserIdentityIntegrationService userIdentityIntegrationService,
        IMeetingsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ICalendarScheduleIntegrationService calendarScheduleIntegrationService,
        IMeetingScheduleIntegrationService meetingScheduleIntegrationService,
        IUserScheduleLockService userScheduleLockService,
        IOrganizationContext organizationContext)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _calendarScheduleIntegrationService = calendarScheduleIntegrationService;
        _meetingScheduleIntegrationService = meetingScheduleIntegrationService;
        _userScheduleLockService = userScheduleLockService;
        _organizationContext = organizationContext;
    }

    public async Task<Result<Guid>> Handle(CreateMeetingCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<Guid>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        await using var scheduleLock = await _userScheduleLockService.TryAcquireAsync(
            currentUserId,
            TimeSpan.FromSeconds(10),
            cancellationToken);

        if (scheduleLock is null)
        {
            return Result<Guid>.Failure(
                Error.Conflict(ErrorCodes.GeneralConflict, "A scheduling operation is already in progress for this user"));
        }

        var participantIds = new HashSet<Guid> { currentUserId };

        if (request.AttendeeIds is { Count: > 0 })
        {
            foreach (var attendeeId in request.AttendeeIds.Distinct())
            {
                if (attendeeId == currentUserId)
                    continue;

                var exists = await _userIdentityIntegrationService.ExistsAsync(attendeeId, cancellationToken);
                if (!exists)
                    return Result<Guid>.Failure(Error.NotFound(ErrorCodes.UserNotFound, $"Attendee {attendeeId} not found"));

                participantIds.Add(attendeeId);
            }
        }

        foreach (var participantId in participantIds)
        {
            var hasMeetingOverlap = await _meetingScheduleIntegrationService.HasOverlapAsync(
                participantId,
                request.StartTime,
                request.EndTime,
                null,
                cancellationToken);

            if (hasMeetingOverlap)
            {
                var participantLabel = participantId == currentUserId
                    ? "organizer"
                    : $"attendee {participantId}";

                return Result<Guid>.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Meeting overlaps with an existing meeting for {participantLabel}"));
            }

            var hasCalendarOverlap = await _calendarScheduleIntegrationService.HasOverlapAsync(
                participantId,
                request.StartTime,
                request.EndTime,
                null,
                cancellationToken);

            if (hasCalendarOverlap)
            {
                var participantLabel = participantId == currentUserId
                    ? "organizer"
                    : $"attendee {participantId}";

                return Result<Guid>.Failure(
                    Error.Validation(
                        ErrorCodes.CalendarEventOverlap,
                        $"Meeting overlaps with an existing calendar event for {participantLabel}"));
            }
        }

        var organizationId = _organizationContext.OrganizationId ?? request.OrganizationId;
        if (!organizationId.HasValue)
        {
            return Result<Guid>.Failure(
                Error.Forbidden(
                    ErrorCodes.OrganizationContextRequired,
                    "Organization context is required for this operation"));
        }

        var parameters = new CreateMeetingParams(
            OrganizerId: currentUserId,
            Title: request.Title,
            StartTime: request.StartTime,
            EndTime: request.EndTime,
            OrganizationId: organizationId.Value,
            TeamId: request.TeamId,
            Description: request.Description,
            Location: request.Location,
            MeetingUrl: request.MeetingUrl,
            AttendeeIds: request.AttendeeIds,
            RequiredAttendees: request.RequiredAttendees);

        var meetingResult = MeetingAggregate.Create(parameters, _dateTimeProvider.UtcNow);

        if (meetingResult.IsFailure)
            return Result<Guid>.Failure(meetingResult.Error);

        await _meetingRepository.AddAsync(meetingResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(meetingResult.Value.Id.Value);
    }
}

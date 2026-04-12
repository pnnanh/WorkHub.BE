using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Meetings.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Meetings.Application.Events;

public sealed class UserDeactivatedRemoveAttendanceHandler : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public UserDeactivatedRemoveAttendanceHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRemoveAttendanceHandler> logger)
        : base(idempotency, logger)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var rangeEnd = utcNow.AddYears(5);

        var organizedMeetings = await _meetingRepository.GetByOrganizerIdAsync(notification.UserId, utcNow, rangeEnd, cancellationToken);
        var attendedMeetings = await _meetingRepository.GetByAttendeeIdAsync(notification.UserId, utcNow, rangeEnd, cancellationToken);

        var cancelledCount = 0;
        foreach (var meeting in organizedMeetings)
        {
            var result = meeting.CancelForSystem(utcNow, "Organizer was deactivated");
            if (result.IsSuccess)
            {
                cancelledCount++;
            }
        }

        var removedCount = 0;
        foreach (var meeting in attendedMeetings)
        {
            var result = meeting.RemoveAttendeeForSystem(notification.UserId);
            if (result.IsSuccess)
            {
                removedCount++;
            }
        }

        if (cancelledCount > 0 || removedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Processed meeting cleanup for deactivated user {UserId}: {CancelledCount} cancelled, {RemovedCount} attendee removals",
            notification.UserId,
            cancelledCount,
            removedCount);

        return $"UserId: {notification.UserId}, MeetingsCancelled: {cancelledCount}, AttendancesRemoved: {removedCount}";
    }
}
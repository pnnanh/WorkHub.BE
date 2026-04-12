using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Meetings.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Meetings.Application.Events;

public sealed class TeamMemberRemovedFromMeetingsHandler : IdempotentDomainEventHandler<TeamMemberRemovedIntegrationEvent>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public TeamMemberRemovedFromMeetingsHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<TeamMemberRemovedFromMeetingsHandler> logger)
        : base(idempotency, logger)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(TeamMemberRemovedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var rangeEnd = utcNow.AddYears(5);

        var meetings = await _meetingRepository.GetByTeamIdAsync(notification.TeamId, utcNow, rangeEnd, cancellationToken);
        var removedCount = 0;

        foreach (var meeting in meetings)
        {
            var result = meeting.RemoveAttendeeForSystem(notification.UserId);
            if (result.IsSuccess)
            {
                removedCount++;
            }
        }

        if (removedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Removed user {UserId} from {MeetingCount} upcoming team meetings for team {TeamId}",
            notification.UserId,
            removedCount,
            notification.TeamId);

        return $"TeamId: {notification.TeamId}, UserId: {notification.UserId}, MeetingsUpdated: {removedCount}";
    }
}
using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Meetings.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Meetings.Application.Events;

public sealed class TeamArchivedCancelMeetingsHandler : IdempotentDomainEventHandler<TeamArchivedIntegrationEvent>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public TeamArchivedCancelMeetingsHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<TeamArchivedCancelMeetingsHandler> logger)
        : base(idempotency, logger)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        TeamArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var rangeEnd = utcNow.AddYears(5);

        var meetings = await _meetingRepository.GetByTeamIdAsync(
            notification.TeamId,
            utcNow,
            rangeEnd,
            cancellationToken);

        var cancelledCount = 0;
        foreach (var meeting in meetings)
        {
            var result = meeting.CancelForSystem(utcNow, "Team was archived");
            if (result.IsSuccess)
            {
                cancelledCount++;
            }
        }

        if (cancelledCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Cancelled {MeetingCount} meetings for archived team {TeamId}",
            cancelledCount,
            notification.TeamId);

        return $"TeamId: {notification.TeamId}, MeetingsCancelled: {cancelledCount}";
    }
}

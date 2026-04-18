using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Meetings.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Meetings.Application.Events;

public sealed class OrganizationArchivedCancelMeetingsHandler : IdempotentDomainEventHandler<OrganizationArchivedIntegrationEvent>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly IMeetingsUnitOfWork _unitOfWork;

    public OrganizationArchivedCancelMeetingsHandler(
        IMeetingRepository meetingRepository,
        IMeetingsUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<OrganizationArchivedCancelMeetingsHandler> logger)
        : base(idempotency, logger)
    {
        _meetingRepository = meetingRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        OrganizationArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var rangeEnd = utcNow.AddYears(5);

        var meetings = await _meetingRepository.GetByOrganizationIdAsync(
            notification.OrganizationId, utcNow, rangeEnd, cancellationToken);

        var cancelledCount = 0;
        foreach (var meeting in meetings)
        {
            var result = meeting.CancelForSystem(utcNow, "Organization was archived");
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
            "Cancelled {MeetingCount} meetings for archived organization {OrganizationId}",
            cancelledCount,
            notification.OrganizationId);

        return $"OrganizationId: {notification.OrganizationId}, MeetingsCancelled: {cancelledCount}";
    }
}

using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Calendar.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Calendar.Application.Events;

public sealed class UserDeactivatedCancelEventsHandler
    : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly ICalendarEventRepository _calendarEventRepository;
    private readonly ICalendarUnitOfWork _unitOfWork;

    public UserDeactivatedCancelEventsHandler(
        ICalendarEventRepository calendarEventRepository,
        ICalendarUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedCancelEventsHandler> logger)
        : base(idempotency, logger)
    {
        _calendarEventRepository = calendarEventRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        UserDeactivatedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var utcNow = DateTime.UtcNow;
        var rangeStart = utcNow.AddYears(-2);
        var rangeEnd = utcNow.AddYears(5);

        var events = await _calendarEventRepository.GetByUserIdAsync(
            notification.UserId,
            rangeStart,
            rangeEnd,
            cancellationToken);

        var deletedCount = 0;

        foreach (var calendarEvent in events.Where(x => x.CreatorId == notification.UserId))
        {
            await _calendarEventRepository.DeleteAsync(calendarEvent, cancellationToken);
            deletedCount++;
        }

        if (deletedCount > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        Logger.LogInformation(
            "Deleted {EventCount} calendar events for deactivated user {UserId}",
            deletedCount,
            notification.UserId);

        return $"UserId: {notification.UserId}, EventsDeleted: {deletedCount}";
    }
}

using Calendar.Domain.Aggregates;
using Calendar.Domain.ValueObjects;

namespace Calendar.Domain.Repositories;

public interface ICalendarEventRepository
{
    System.Threading.Tasks.Task<CalendarEvent?> GetByIdAsync(CalendarEventId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<CalendarEvent>> GetByUserIdAsync(Guid userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<CalendarEvent>> GetOverlappingEventsAsync(Guid userId, DateTimeRange timeRange, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<bool> HasOverlapAsync(Guid userId, DateTimeRange timeRange, Guid? excludeEventId = null, CancellationToken cancellationToken = default);
}

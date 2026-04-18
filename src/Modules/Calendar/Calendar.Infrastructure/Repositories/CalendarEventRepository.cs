using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using Calendar.Infrastructure.EF;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Infrastructure.Repositories;

public sealed class CalendarEventRepository : EfRepositoryBase<CalendarEventAggregate, CalendarDbContext>, ICalendarEventRepository
{
    public CalendarEventRepository(CalendarDbContext context) : base(context) { }

    public async System.Threading.Tasks.Task<CalendarEventAggregate?> GetByIdAsync(
        CalendarEventId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.CalendarEvents
            .Include("_attendees")
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<CalendarEventAggregate>> GetByUserIdAsync(
        Guid userId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        var attendeeEventIds = await _context.EventAttendees
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "CalendarEventId_FK"))
            .ToListAsync(cancellationToken);

        return await _context.CalendarEvents
            .AsNoTracking()
            .Include("_attendees")
            .Where(e =>
                e.CreatorId == userId ||
                attendeeEventIds.Contains(Microsoft.EntityFrameworkCore.EF.Property<Guid>(e, "Id_Guid")))
            .Where(e => Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "StartTime") < endDate &&
                        Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "EndTime") > startDate)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<CalendarEventAggregate>> GetOverlappingEventsAsync(
        Guid userId,
        DateTimeRange timeRange,
        CancellationToken cancellationToken = default)
    {
        return await _context.CalendarEvents
            .Include("_attendees")
            .Where(e => e.CreatorId == userId)
            .Where(e => Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "StartTime") < timeRange.EndTime &&
                        Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "EndTime") > timeRange.StartTime)
            .ToListAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task AddAsync(
        CalendarEventAggregate calendarEvent,
        CancellationToken cancellationToken = default)
        => AddEntityAsync(calendarEvent, cancellationToken);

    public System.Threading.Tasks.Task UpdateAsync(
        CalendarEventAggregate calendarEvent,
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(calendarEvent);

    public System.Threading.Tasks.Task DeleteAsync(
        CalendarEventAggregate calendarEvent,
        CancellationToken cancellationToken = default)
    {
        _context.CalendarEvents.Remove(calendarEvent);
        return System.Threading.Tasks.Task.CompletedTask;
    }

    public async System.Threading.Tasks.Task<bool> HasOverlapAsync(
        Guid userId,
        DateTimeRange timeRange,
        Guid? excludeEventId = null,
        CancellationToken cancellationToken = default)
    {
        var attendeeEventIds = _context.EventAttendees
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "CalendarEventId_FK"));

        var query = _context.CalendarEvents
            .Where(e =>
                e.CreatorId == userId ||
                attendeeEventIds.Contains(Microsoft.EntityFrameworkCore.EF.Property<Guid>(e, "Id_Guid")))
            .Where(e => Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "StartTime") < timeRange.EndTime &&
                        Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "EndTime") > timeRange.StartTime);

        if (excludeEventId.HasValue)
        {
            query = query.Where(e => e.Id != CalendarEventId.From(excludeEventId.Value));
        }

        return await query.AnyAsync(cancellationToken);
    }
}

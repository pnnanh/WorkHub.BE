using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using Calendar.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using CalendarEventAggregate = Calendar.Domain.Aggregates.CalendarEvent;

namespace Calendar.Infrastructure.Repositories;

public sealed class CalendarEventRepository : ICalendarEventRepository
{
    private readonly CalendarDbContext _context;

    public CalendarEventRepository(CalendarDbContext context)
    {
        _context = context;
    }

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
        return await _context.CalendarEvents
            .Include("_attendees")
            .Where(e => e.CreatorId == userId || 
                        _context.EventAttendees.Any(a => 
                            Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "CalendarEventId_FK") == Microsoft.EntityFrameworkCore.EF.Property<Guid>(e, "Id_Guid") && 
                            a.UserId == userId))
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

    public async System.Threading.Tasks.Task AddAsync(
        CalendarEventAggregate calendarEvent,
        CancellationToken cancellationToken = default)
    {
        await _context.CalendarEvents.AddAsync(calendarEvent, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        CalendarEventAggregate calendarEvent,
        CancellationToken cancellationToken = default)
    {
        _context.CalendarEvents.Update(calendarEvent);
        return System.Threading.Tasks.Task.CompletedTask;
    }

    public async System.Threading.Tasks.Task<bool> HasOverlapAsync(
        Guid userId,
        DateTimeRange timeRange,
        Guid? excludeEventId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CalendarEvents
            .Where(e => e.CreatorId == userId)
            .Where(e => Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "StartTime") < timeRange.EndTime &&
                        Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "EndTime") > timeRange.StartTime);

        if (excludeEventId.HasValue)
        {
            query = query.Where(e => e.Id != CalendarEventId.From(excludeEventId.Value));
        }

        return await query.AnyAsync(cancellationToken);
    }
}

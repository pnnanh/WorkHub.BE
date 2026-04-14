using Calendar.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;

namespace Calendar.Infrastructure.Services;

public sealed class CalendarScheduleIntegrationService : ICalendarScheduleIntegrationService
{
    private readonly CalendarDbContext _dbContext;

    public CalendarScheduleIntegrationService(CalendarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> HasOverlapAsync(
        Guid userId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeCalendarEventId = null,
        CancellationToken cancellationToken = default)
    {
        var attendeeEventIds = _dbContext.EventAttendees
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "CalendarEventId_FK"));

        var query = _dbContext.CalendarEvents
            .AsNoTracking()
            .Where(e =>
                e.CreatorId == userId ||
                attendeeEventIds.Contains(Microsoft.EntityFrameworkCore.EF.Property<Guid>(e, "Id_Guid")))
            .Where(e => Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "StartTime") < endTime &&
                        Microsoft.EntityFrameworkCore.EF.Property<DateTime>(e.TimeRange, "EndTime") > startTime);

        if (excludeCalendarEventId.HasValue)
        {
            query = query.Where(e => Microsoft.EntityFrameworkCore.EF.Property<Guid>(e, "Id_Guid") != excludeCalendarEventId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }
}

using Meetings.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Interfaces;

namespace Meetings.Infrastructure.Services;

public sealed class MeetingScheduleIntegrationService : IMeetingScheduleIntegrationService
{
    private readonly MeetingsDbContext _dbContext;

    public MeetingScheduleIntegrationService(MeetingsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> HasOverlapAsync(
        Guid userId,
        DateTime startTime,
        DateTime endTime,
        Guid? excludeMeetingId = null,
        CancellationToken cancellationToken = default)
    {
        var attendeeMeetingIds = _dbContext.MeetingAttendees
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "MeetingId_FK"));

        var query = _dbContext.Meetings
            .AsNoTracking()
            .Where(m =>
                m.OrganizerId == userId ||
                attendeeMeetingIds.Contains(Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "Id_Guid")))
            .Where(m => m.StartTime < endTime && m.EndTime > startTime);

        if (excludeMeetingId.HasValue)
        {
            query = query.Where(m => Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "Id_Guid") != excludeMeetingId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }
}

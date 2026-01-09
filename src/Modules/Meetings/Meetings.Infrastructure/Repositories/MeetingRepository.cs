using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using Meetings.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.Repositories;

public sealed class MeetingRepository : IMeetingRepository
{
    private readonly MeetingsDbContext _context;

    public MeetingRepository(MeetingsDbContext context)
    {
        _context = context;
    }

    public async System.Threading.Tasks.Task<MeetingAggregate?> GetByIdAsync(
        MeetingId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<MeetingAggregate>> GetByOrganizerIdAsync(
        Guid organizerId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .Where(m => m.OrganizerId == organizerId)
            .Where(m => m.StartTime >= startDate && m.StartTime <= endDate)
            .OrderBy(m => m.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<MeetingAggregate>> GetByAttendeeIdAsync(
        Guid attendeeId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .Where(m => _context.MeetingAttendees.Any(a => 
                Microsoft.EntityFrameworkCore.EF.Property<Guid>(a, "MeetingId_FK") == Microsoft.EntityFrameworkCore.EF.Property<Guid>(m, "Id_Guid") && 
                a.UserId == attendeeId))
            .Where(m => m.StartTime >= startDate && m.StartTime <= endDate)
            .OrderBy(m => m.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task AddAsync(
        MeetingAggregate meeting,
        CancellationToken cancellationToken = default)
    {
        await _context.Meetings.AddAsync(meeting, cancellationToken);
    }

    public System.Threading.Tasks.Task UpdateAsync(
        MeetingAggregate meeting,
        CancellationToken cancellationToken = default)
    {
        _context.Meetings.Update(meeting);
        return System.Threading.Tasks.Task.CompletedTask;
    }
}

using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using Meetings.Infrastructure.EF;
using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using MeetingAggregate = Meetings.Domain.Aggregates.Meeting;

namespace Meetings.Infrastructure.Repositories;

public sealed class MeetingRepository : EfRepositoryBase<MeetingAggregate, MeetingsDbContext>, IMeetingRepository
{
    public MeetingRepository(MeetingsDbContext context) : base(context) { }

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

    public async System.Threading.Tasks.Task<List<MeetingAggregate>> GetByIdsAsync(
        IReadOnlyList<MeetingId> ids,
        CancellationToken cancellationToken = default)
    {
        var rawIds = ids.Select(id => id.Value).ToList();
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .Where(m => rawIds.Contains(m.Id.Value))
            .ToListAsync(cancellationToken);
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

    public async System.Threading.Tasks.Task<List<MeetingAggregate>> GetByOrganizationIdAsync(
        Guid organizationId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .Where(m => m.OrganizationId == organizationId)
            .Where(m => m.StartTime >= startDate && m.StartTime <= endDate)
            .OrderBy(m => m.StartTime)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<MeetingAggregate>> GetByTeamIdAsync(
        Guid teamId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _context.Meetings
            .Include("_attendees")
            .Include("_agendaItems")
            .Include("_actionItems")
            .Where(m => m.TeamId == teamId)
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

    public System.Threading.Tasks.Task AddAsync(
        MeetingAggregate meeting,
        CancellationToken cancellationToken = default)
        => AddEntityAsync(meeting, cancellationToken);

    public System.Threading.Tasks.Task UpdateAsync(
        MeetingAggregate meeting,
        CancellationToken cancellationToken = default)
        => UpdateEntityAsync(meeting);
}

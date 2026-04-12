using Meetings.Domain.Aggregates;

namespace Meetings.Domain.Repositories;

public interface IMeetingRepository
{
    System.Threading.Tasks.Task<Meeting?> GetByIdAsync(MeetingId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Meeting>> GetByIdsAsync(IReadOnlyList<MeetingId> ids, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Meeting>> GetByOrganizationIdAsync(Guid organizationId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Meeting>> GetByTeamIdAsync(Guid teamId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Meeting>> GetByOrganizerIdAsync(Guid organizerId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<Meeting>> GetByAttendeeIdAsync(Guid attendeeId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(Meeting meeting, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task UpdateAsync(Meeting meeting, CancellationToken cancellationToken = default);
}

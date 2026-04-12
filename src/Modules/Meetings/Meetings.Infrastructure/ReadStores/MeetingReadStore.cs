using Meetings.Application.Queries.GetUpcomingMeetings;
using Meetings.Application.Queries.SearchMeetings;
using Meetings.Application.ReadStores;
using BuildingBlocks.Pagination;
using Meetings.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using MeetingStatusEnum = SharedKernel.Domain.Enums.MeetingStatus;

namespace Meetings.Infrastructure.ReadStores;

public sealed class MeetingReadStore : IMeetingReadStore
{
    private readonly MeetingsDbContext _context;

    public MeetingReadStore(MeetingsDbContext context)
    {
        _context = context;
    }

    public async Task<SearchMeetingsResponse> SearchMeetingsAsync(SearchMeetingsQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = _context.Meetings.AsQueryable();

        if (query.OrganizationId != Guid.Empty)
            dbQuery = dbQuery.Where(m => m.OrganizationId == query.OrganizationId);

        if (query.TeamId.HasValue)
            dbQuery = dbQuery.Where(m => m.TeamId == query.TeamId.Value);

        // Filter by status if provided
        if (query.Status.HasValue)
            dbQuery = dbQuery.Where(m => m.Status == query.Status.Value);

        // Filter by date range
        if (query.StartDateFrom.HasValue)
            dbQuery = dbQuery.Where(m => m.StartTime >= query.StartDateFrom.Value);

        if (query.StartDateTo.HasValue)
            dbQuery = dbQuery.Where(m => m.StartTime <= query.StartDateTo.Value);

        // Search term
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            dbQuery = dbQuery.Where(m => m.Title.Value.Contains(query.SearchTerm) ||
                                    (m.Description != null && m.Description.Contains(query.SearchTerm)));

        var projectedQuery = dbQuery
            .OrderBy(m => m.StartTime)
            .Select(m => new MeetingSearchResultDto(
                m.Id.Value,
                m.Title.Value,
                m.Description,
                m.StartTime,
                m.EndTime,
                m.Status,
                m.OrganizationId ?? Guid.Empty,
                m.Attendees.Count,
                m.CreatedAt
            ));

        var pagedMeetings = await projectedQuery.ToPagedListAsync(
            query.PageNumber,
            query.PageSize,
            cancellationToken);

        return new SearchMeetingsResponse(
            pagedMeetings.Items,
            pagedMeetings.TotalCount,
            pagedMeetings.PageNumber,
            pagedMeetings.PageSize
        );
    }

    public async Task<List<UpcomingMeetingDto>> GetUpcomingMeetingsAsync(
        Guid organizationId,
        Guid? userId,
        int daysAhead,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var endDate = now.AddDays(daysAhead);

        var query = _context.Meetings
            .Where(m => m.OrganizationId == organizationId)
            .Where(m => m.StartTime >= now && m.StartTime <= endDate)
            .Where(m => m.Status == MeetingStatusEnum.Scheduled);

        if (userId.HasValue)
        {
            query = query.Where(m => m.Attendees.Any(a => a.UserId == userId.Value));
        }

        return await query
            .OrderBy(m => m.StartTime)
            .Select(m => new UpcomingMeetingDto(
                m.Id.Value,
                m.Title.Value,
                m.StartTime,
                m.EndTime,
                m.Attendees.Count,
                userId.HasValue && m.OrganizerId == userId.Value
            ))
            .ToListAsync(cancellationToken);
    }
}

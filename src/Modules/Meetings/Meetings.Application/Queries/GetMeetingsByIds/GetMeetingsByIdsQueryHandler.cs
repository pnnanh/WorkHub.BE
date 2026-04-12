using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Application.Queries.GetMeetingDetails;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;

namespace Meetings.Application.Queries.GetMeetingsByIds;

internal sealed class GetMeetingsByIdsQueryHandler
    : IQueryHandler<GetMeetingsByIdsQuery, Result<List<MeetingDetailsDto>>>
{
    private readonly IMeetingRepository _meetingRepository;

    public GetMeetingsByIdsQueryHandler(IMeetingRepository meetingRepository)
    {
        _meetingRepository = meetingRepository;
    }

    public async Task<Result<List<MeetingDetailsDto>>> Handle(
        GetMeetingsByIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.MeetingIds.Count == 0)
            return Result<List<MeetingDetailsDto>>.Success(new List<MeetingDetailsDto>());

        var ids = request.MeetingIds.Select(id => MeetingId.From(id)).ToList();
        var meetings = await _meetingRepository.GetByIdsAsync(ids, cancellationToken);

        var dtos = meetings.Select(meeting => new MeetingDetailsDto(
            meeting.Id.Value,
            meeting.OrganizerId,
            meeting.OrganizationId,
            meeting.TeamId,
            meeting.Title.Value,
            meeting.Description,
            meeting.StartTime,
            meeting.EndTime,
            meeting.ActualStartTime,
            meeting.ActualEndTime,
            meeting.Status,
            meeting.Location,
            meeting.MeetingUrl,
            meeting.Minutes,
            meeting.Attendees.Select(a => new MeetingAttendeeDto(
                a.UserId,
                a.IsRequired,
                a.ResponseStatus,
                a.JoinedAt,
                a.LeftAt)).ToList(),
            meeting.AgendaItems.Select(a => new AgendaItemDto(
                a.Id,
                a.Title,
                a.Description,
                a.DurationMinutes,
                a.Order)).ToList(),
            meeting.ActionItems.Select(a => new ActionItemDto(
                a.Id,
                a.Description,
                a.AssignedToId,
                a.DueDate,
                a.Status,
                a.CompletedAt)).ToList(),
            meeting.CreatedAt,
            meeting.UpdatedAt)).ToList();

        return Result<List<MeetingDetailsDto>>.Success(dtos);
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.GetMeetingDetails;

internal sealed class GetMeetingDetailsQueryHandler
    : IQueryHandler<GetMeetingDetailsQuery, Result<MeetingDetailsDto>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetMeetingDetailsQueryHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<MeetingDetailsDto>> Handle(
        GetMeetingDetailsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<MeetingDetailsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
        {
            return Result<MeetingDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));
        }

        if (meeting.OrganizerId != currentUserId && !meeting.IsAttendee(currentUserId))
        {
            return Result<MeetingDetailsDto>.Failure(
                Error.Forbidden(ErrorCodes.MeetingNotAuthorized, "You are not authorized to view this meeting"));
        }

        var attendeeDtos = meeting.Attendees.Select(a => new MeetingAttendeeDto(
            a.UserId,
            a.IsRequired,
            a.ResponseStatus,
            a.JoinedAt,
            a.LeftAt)).ToList();

        var agendaDtos = meeting.AgendaItems.Select(a => new AgendaItemDto(
            a.Id,
            a.Title,
            a.Description,
            a.DurationMinutes,
            a.Order)).ToList();

        var actionItemDtos = meeting.ActionItems.Select(a => new ActionItemDto(
            a.Id,
            a.Description,
            a.AssignedToId,
            a.DueDate,
            a.Status,
            a.CompletedAt)).ToList();

        var dto = new MeetingDetailsDto(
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
            attendeeDtos,
            agendaDtos,
            actionItemDtos,
            meeting.CreatedAt,
            meeting.UpdatedAt);

        return Result<MeetingDetailsDto>.Success(dto);
    }
}

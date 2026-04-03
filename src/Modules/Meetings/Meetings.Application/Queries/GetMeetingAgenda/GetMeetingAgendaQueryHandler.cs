using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.GetMeetingAgenda;

internal sealed class GetMeetingAgendaQueryHandler 
    : IQueryHandler<GetMeetingAgendaQuery, Result<List<AgendaItemDto>>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetMeetingAgendaQueryHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<AgendaItemDto>>> Handle(
        GetMeetingAgendaQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<List<AgendaItemDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result<List<AgendaItemDto>>.Failure(
                Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        // Check if current user is organizer or attendee
        if (meeting.OrganizerId != currentUserId && !meeting.IsAttendee(currentUserId))
            return Result<List<AgendaItemDto>>.Failure(
                Error.Forbidden(ErrorCodes.MeetingNotAuthorized, "User is not authorized to view this meeting"));

        var agendaItems = meeting.AgendaItems
            .OrderBy(a => a.Order)
            .Select(a => new AgendaItemDto(
                a.Id,
                a.Title,
                a.Description,
                a.DurationMinutes,
                a.Order,
                a.CreatedAt
            )).ToList();

        return Result<List<AgendaItemDto>>.Success(agendaItems);
    }
}

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.GetMeetingAttendees;

internal sealed class GetMeetingAttendeesQueryHandler 
    : IQueryHandler<GetMeetingAttendeesQuery, Result<List<MeetingAttendeeDto>>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetMeetingAttendeesQueryHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<MeetingAttendeeDto>>> Handle(
        GetMeetingAttendeesQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<List<MeetingAttendeeDto>>.Failure(Error.Unauthorized("User.NotAuthenticated", "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result<List<MeetingAttendeeDto>>.Failure(
                Error.NotFound("Meeting.NotFound", "Meeting not found"));

        // Check if current user is organizer or attendee
        if (meeting.OrganizerId != currentUserId && !meeting.IsAttendee(currentUserId))
            return Result<List<MeetingAttendeeDto>>.Failure(
                Error.Forbidden("Meeting.NotAuthorized", "User is not authorized to view this meeting"));

        var attendees = meeting.Attendees.Select(a => new MeetingAttendeeDto(
            a.UserId,
            null, // Would be populated via join with Users module
            null,
            a.IsRequired,
            a.ResponseStatus,
            DateTime.UtcNow, // Placeholder - AddedAt not available on entity
            a.RespondedAt
        )).ToList();

        return Result<List<MeetingAttendeeDto>>.Success(attendees);
    }
}

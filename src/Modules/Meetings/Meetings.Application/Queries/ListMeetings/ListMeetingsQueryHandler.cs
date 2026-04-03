using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.ListMeetings;

internal sealed class ListMeetingsQueryHandler
    : IQueryHandler<ListMeetingsQuery, Result<List<MeetingListItemDto>>>
{
    private readonly IMeetingRepository _meetingRepository;
    private readonly ICurrentUserService _currentUserService;

    public ListMeetingsQueryHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<MeetingListItemDto>>> Handle(
        ListMeetingsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<List<MeetingListItemDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var startDate = request.StartDate ?? DateTime.UtcNow.AddMonths(-1);
        var endDate = request.EndDate ?? DateTime.UtcNow.AddMonths(3);

        // Get meetings where user is organizer or attendee
        var organizerMeetings = await _meetingRepository.GetByOrganizerIdAsync(
            currentUserId,
            startDate,
            endDate,
            cancellationToken);

        var attendeeMeetings = await _meetingRepository.GetByAttendeeIdAsync(
            currentUserId,
            startDate,
            endDate,
            cancellationToken);

        var allMeetings = organizerMeetings
            .Union(attendeeMeetings)
            .Distinct()
            .ToList();

        // Filter by status if provided
        if (request.Status.HasValue)
        {
            allMeetings = allMeetings
                .Where(m => m.Status == request.Status.Value)
                .ToList();
        }

        var dtos = allMeetings
            .OrderBy(m => m.StartTime)
            .Select(m => new MeetingListItemDto(
                m.Id.Value,
                m.Title.Value,
                m.StartTime,
                m.EndTime,
                m.Status,
                m.OrganizerId,
                m.Attendees.Count,
                m.Location))
            .ToList();

        return Result<List<MeetingListItemDto>>.Success(dtos);
    }
}

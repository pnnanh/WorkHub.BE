using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Meetings.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.ListMeetings;

internal sealed class ListMeetingsQueryHandler
    : IQueryHandler<ListMeetingsQuery, Result<PagedList<MeetingListItemDto>>>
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

    public async Task<Result<PagedList<MeetingListItemDto>>> Handle(
        ListMeetingsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<PagedList<MeetingListItemDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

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

        var ordered = allMeetings
            .OrderBy(m => m.StartTime)
            .ToList();

        var totalCount = ordered.Count;
        var pageSize = Math.Max(1, Math.Min(request.PageSize, 100));
        var pageNumber = Math.Max(1, request.PageNumber);

        var dtos = ordered
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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

        return Result<PagedList<MeetingListItemDto>>.Success(
            PagedList<MeetingListItemDto>.Create(dtos, pageNumber, pageSize, totalCount));
    }
}

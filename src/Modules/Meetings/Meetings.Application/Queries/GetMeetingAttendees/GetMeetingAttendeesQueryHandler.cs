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
    private readonly IUserIdentityIntegrationService _userIdentityIntegrationService;

    public GetMeetingAttendeesQueryHandler(
        IMeetingRepository meetingRepository,
        ICurrentUserService currentUserService,
        IUserIdentityIntegrationService userIdentityIntegrationService)
    {
        _meetingRepository = meetingRepository;
        _currentUserService = currentUserService;
        _userIdentityIntegrationService = userIdentityIntegrationService;
    }

    public async Task<Result<List<MeetingAttendeeDto>>> Handle(
        GetMeetingAttendeesQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<MeetingAttendeeDto>>.Failure(
                Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var meeting = await _meetingRepository.GetByIdAsync(
            MeetingId.From(request.MeetingId),
            cancellationToken);

        if (meeting is null)
            return Result<List<MeetingAttendeeDto>>.Failure(
                Error.NotFound(ErrorCodes.MeetingNotFound, "Meeting not found"));

        // Check if current user is organizer or attendee
        if (meeting.OrganizerId != currentUserId && !meeting.IsAttendee(currentUserId))
            return Result<List<MeetingAttendeeDto>>.Failure(
                Error.Forbidden(ErrorCodes.MeetingNotAuthorized, "User is not authorized to view this meeting"));

        var attendeeUserIds = meeting.Attendees
            .Select(a => a.UserId)
            .Distinct()
            .ToList();

        var userLookupTasks = attendeeUserIds.ToDictionary(
            userId => userId,
            userId => _userIdentityIntegrationService.GetByIdAsync(userId, cancellationToken));

        await Task.WhenAll(userLookupTasks.Values);

        var usersById = userLookupTasks.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Result);

        var attendees = meeting.Attendees
            .Select(a =>
            {
                usersById.TryGetValue(a.UserId, out var user);
                return new MeetingAttendeeDto(
                    a.UserId,
                    FormatDisplayName(user),
                    user?.Email,
                    a.IsRequired,
                    a.ResponseStatus,
                    a.CreatedAt,
                    a.RespondedAt);
            })
            .ToList();

        return Result<List<MeetingAttendeeDto>>.Success(attendees);
    }

    private static string? FormatDisplayName(IntegrationUserInfo? user)
    {
        if (user is null)
            return null;

        var fullName = $"{user.FirstName} {user.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? user.Email : fullName;
    }
}

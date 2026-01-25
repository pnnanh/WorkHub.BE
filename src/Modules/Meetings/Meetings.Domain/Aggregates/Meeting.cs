using BuildingBlocks.Domain;
using BuildingBlocks.Result;
using Meetings.Domain.Entities;
using Meetings.Domain.Events;
using Meetings.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Meetings.Domain.Aggregates;

public sealed class Meeting : AggregateRoot<MeetingId>
{
    private readonly List<MeetingAttendee> _attendees = new();
    private readonly List<AgendaItem> _agendaItems = new();
    private readonly List<ActionItem> _actionItems = new();

    public Guid OrganizerId { get; private set; }
    public MeetingTitle Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime StartTime { get; private set; }
    public DateTime EndTime { get; private set; }
    public DateTime? ActualStartTime { get; private set; }
    public DateTime? ActualEndTime { get; private set; }
    public MeetingStatus Status { get; private set; }
    public string? Location { get; private set; }
    public string? MeetingUrl { get; private set; }
    public string? Minutes { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<MeetingAttendee> Attendees => _attendees.AsReadOnly();
    public IReadOnlyCollection<AgendaItem> AgendaItems => _agendaItems.AsReadOnly();
    public IReadOnlyCollection<ActionItem> ActionItems => _actionItems.AsReadOnly();

    private Meeting() { } // EF Core

    private Meeting(
        MeetingId id,
        Guid organizerId,
        MeetingTitle title,
        string? description,
        DateTime startTime,
        DateTime endTime,
        string? location,
        string? meetingUrl) : base(id)
    {
        OrganizerId = organizerId;
        Title = title;
        Description = description;
        StartTime = startTime;
        EndTime = endTime;
        Status = MeetingStatus.Scheduled;
        Location = location;
        MeetingUrl = meetingUrl;
    }

    public static Result<Meeting> Create(
        Guid organizerId,
        string title,
        string? description,
        DateTime startTime,
        DateTime endTime,
        string? location,
        string? meetingUrl,
        List<Guid>? attendeeIds = null,
        bool? requiredAttendees = null)
    {
        var titleResult = MeetingTitle.Create(title);
        if (titleResult.IsFailure)
            return Result<Meeting>.Failure(titleResult.Error);

        if (endTime <= startTime)
            return Result<Meeting>.Failure(
                Error.Validation("Meeting.InvalidTimeRange", "End time must be after start time"));

        if (startTime < DateTime.UtcNow.AddMinutes(-5))
            return Result<Meeting>.Failure(
                Error.Validation("Meeting.PastStartTime", "Start time cannot be in the past"));

        var id = MeetingId.New();
        var meeting = new Meeting(
            id,
            organizerId,
            titleResult.Value,
            description,
            startTime,
            endTime,
            location,
            meetingUrl);

        // Add attendees
        if (attendeeIds != null && attendeeIds.Any())
        {
            foreach (var attendeeId in attendeeIds.Distinct())
            {
                if (attendeeId != organizerId) // Don't add organizer as attendee
                {
                    var attendee = new MeetingAttendee(
                        Guid.NewGuid(),
                        id.Value,
                        attendeeId,
                        requiredAttendees ?? true);
                    meeting._attendees.Add(attendee);
                }
            }
        }

        meeting.RaiseDomainEvent(new MeetingCreatedDomainEvent(
            id.Value,
            organizerId,
            titleResult.Value.Value,
            startTime,
            endTime,
            attendeeIds ?? new List<Guid>()));

        return Result<Meeting>.Success(meeting);
    }

    public Result Update(
        string title,
        string? description,
        DateTime startTime,
        DateTime endTime,
        string? location,
        string? meetingUrl)
    {
        if (Status == MeetingStatus.Completed || Status == MeetingStatus.Cancelled)
            return Result.Failure(
                Error.Validation("Meeting.CannotUpdate", "Cannot update completed or cancelled meeting"));

        var titleResult = MeetingTitle.Create(title);
        if (titleResult.IsFailure)
            return Result.Failure(titleResult.Error);

        if (endTime <= startTime)
            return Result.Failure(
                Error.Validation("Meeting.InvalidTimeRange", "End time must be after start time"));

        Title = titleResult.Value;
        Description = description;
        StartTime = startTime;
        EndTime = endTime;
        Location = location;
        MeetingUrl = meetingUrl;

        RaiseDomainEvent(new MeetingUpdatedDomainEvent(
            Id.Value,
            title,
            startTime,
            endTime));

        return Result.Success();
    }

    public Result Reschedule(DateTime newStartTime, DateTime newEndTime)
    {
        if (Status != MeetingStatus.Scheduled)
            return Result.Failure(
                Error.Validation("Meeting.CannotReschedule", "Can only reschedule scheduled meetings"));

        if (newEndTime <= newStartTime)
            return Result.Failure(
                Error.Validation("Meeting.InvalidTimeRange", "End time must be after start time"));

        if (newStartTime < DateTime.UtcNow)
            return Result.Failure(
                Error.Validation("Meeting.PastStartTime", "Cannot reschedule to past time"));

        StartTime = newStartTime;
        EndTime = newEndTime;

        RaiseDomainEvent(new MeetingRescheduledDomainEvent(
            Id.Value,
            newStartTime,
            newEndTime,
            _attendees.Select(a => a.UserId).ToList()));

        return Result.Success();
    }

    public Result AddAttendee(Guid userId, bool isRequired)
    {
        if (Status != MeetingStatus.Scheduled)
            return Result.Failure(
                Error.Validation("Meeting.CannotAddAttendee", "Cannot add attendees to non-scheduled meetings"));

        if (_attendees.Any(a => a.UserId == userId))
            return Result.Failure(
                Error.Validation("Meeting.AttendeeAlreadyExists", "User is already an attendee"));

        if (userId == OrganizerId)
            return Result.Failure(
                Error.Validation("Meeting.OrganizerAsAttendee", "Organizer cannot be added as attendee"));

        var attendee = new MeetingAttendee(
            Guid.NewGuid(),
            Id.Value,
            userId,
            isRequired);

        _attendees.Add(attendee);

        RaiseDomainEvent(new AttendeeAddedDomainEvent(Id.Value, userId, isRequired));

        return Result.Success();
    }

    public Result RemoveAttendee(Guid userId)
    {
        if (Status != MeetingStatus.Scheduled)
            return Result.Failure(
                Error.Validation("Meeting.CannotRemoveAttendee", "Cannot remove attendees from non-scheduled meetings"));

        var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
        if (attendee is null)
            return Result.Failure(
                Error.NotFound("Meeting.AttendeeNotFound", "Attendee not found"));

        _attendees.Remove(attendee);

        RaiseDomainEvent(new AttendeeRemovedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result Start()
    {
        if (Status != MeetingStatus.Scheduled)
            return Result.Failure(
                Error.Validation("Meeting.AlreadyStarted", "Meeting has already started or is not scheduled"));

        // Allow starting within ±5 minutes of scheduled time
        var now = DateTime.UtcNow;
        if (now < StartTime.AddMinutes(-5) || now > StartTime.AddMinutes(5))
            return Result.Failure(
                Error.Validation("Meeting.NotStartTime", "Meeting can only be started within 5 minutes of scheduled time"));

        Status = MeetingStatus.InProgress;
        ActualStartTime = now;

        RaiseDomainEvent(new MeetingStartedDomainEvent(Id.Value, now));

        return Result.Success();
    }

    public Result End()
    {
        if (Status != MeetingStatus.InProgress)
            return Result.Failure(
                Error.Validation("Meeting.NotInProgress", "Meeting is not in progress"));

        Status = MeetingStatus.Completed;
        ActualEndTime = DateTime.UtcNow;

        RaiseDomainEvent(new MeetingEndedDomainEvent(Id.Value, ActualEndTime.Value));

        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status == MeetingStatus.Completed)
            return Result.Failure(
                Error.Validation("Meeting.AlreadyCompleted", "Cannot cancel completed meeting"));

        if (Status == MeetingStatus.Cancelled)
            return Result.Failure(
                Error.Validation("Meeting.AlreadyCancelled", "Meeting is already cancelled"));

        Status = MeetingStatus.Cancelled;

        RaiseDomainEvent(new MeetingCancelledDomainEvent(
            Id.Value,
            _attendees.Select(a => a.UserId).ToList()));

        return Result.Success();
    }

    public Result AddAgendaItem(string title, string? description, int durationMinutes)
    {
        if (Status == MeetingStatus.Completed || Status == MeetingStatus.Cancelled)
            return Result.Failure(
                Error.Validation("Meeting.CannotAddAgenda", "Cannot add agenda to completed or cancelled meeting"));

        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure(
                Error.Validation("AgendaItem.TitleRequired", "Agenda item title is required"));

        if (durationMinutes <= 0)
            return Result.Failure(
                Error.Validation("AgendaItem.InvalidDuration", "Duration must be positive"));

        var order = _agendaItems.Count + 1;
        var agendaItem = new AgendaItem(
            Guid.NewGuid(),
            Id.Value,
            title,
            description,
            durationMinutes,
            order);

        _agendaItems.Add(agendaItem);

        RaiseDomainEvent(new AgendaItemAddedDomainEvent(Id.Value, title));

        return Result.Success();
    }

    public Result UpdateAgendaItem(Guid agendaItemId, string title, string? description, int durationMinutes)
    {
        var agendaItem = _agendaItems.FirstOrDefault(a => a.Id == agendaItemId);
        if (agendaItem is null)
            return Result.Failure(
                Error.NotFound("AgendaItem.NotFound", "Agenda item not found"));

        agendaItem.Update(title, description, durationMinutes);

        RaiseDomainEvent(new AgendaItemUpdatedDomainEvent(Id.Value, agendaItemId, title));

        return Result.Success();
    }

    public Result DeleteAgendaItem(Guid agendaItemId)
    {
        if (Status == MeetingStatus.Completed || Status == MeetingStatus.Cancelled)
            return Result.Failure(
                Error.Validation("Meeting.CannotDeleteAgenda", "Cannot delete agenda from completed or cancelled meeting"));

        var agendaItem = _agendaItems.FirstOrDefault(a => a.Id == agendaItemId);
        if (agendaItem is null)
            return Result.Failure(
                Error.NotFound("AgendaItem.NotFound", "Agenda item not found"));

        _agendaItems.Remove(agendaItem);

        // Re-order remaining agenda items
        for (int i = 0; i < _agendaItems.Count; i++)
        {
            _agendaItems[i].UpdateOrder(i + 1);
        }

        RaiseDomainEvent(new AgendaItemDeletedDomainEvent(Id.Value, agendaItemId));

        return Result.Success();
    }

    public Result AddMinutes(string content, List<(string description, Guid? assignedToId, DateTime? dueDate)>? actionItems = null)
    {
        if (Status == MeetingStatus.Scheduled)
            return Result.Failure(
                Error.Validation("Meeting.NotStarted", "Cannot add minutes to scheduled meeting"));

        Minutes = content;

        // Add action items
        if (actionItems != null && actionItems.Any())
        {
            foreach (var (description, assignedToId, dueDate) in actionItems)
            {
                var actionItem = new ActionItem(
                    Guid.NewGuid(),
                    Id.Value,
                    description,
                    assignedToId,
                    dueDate);
                _actionItems.Add(actionItem);
            }
        }

        RaiseDomainEvent(new MinutesAddedDomainEvent(Id.Value, content, actionItems?.Count ?? 0));

        return Result.Success();
    }

    public Result UpdateMinutes(string content)
    {
        if (Status != MeetingStatus.Completed)
            return Result.Failure(
                Error.Validation("Meeting.NotCompleted", "Can only update minutes of completed meetings"));

        if (DateTime.UtcNow > ActualEndTime?.AddHours(24))
            return Result.Failure(
                Error.Validation("Meeting.MinutesUpdateExpired", "Cannot update minutes more than 24 hours after meeting"));

        Minutes = content;

        RaiseDomainEvent(new MinutesUpdatedDomainEvent(Id.Value, content));

        return Result.Success();
    }

    public Result Cancel(Guid requestingUserId, string? cancellationReason = null)
    {
        // Only organizer can cancel
        if (requestingUserId != OrganizerId)
            return Result.Failure(
                Error.Validation("Meeting.NotOrganizer", "Only the meeting organizer can cancel"));

        // Cannot cancel before meeting starts (must be before or at start time)
        if (DateTime.UtcNow > StartTime)
            return Result.Failure(
                Error.Validation("Meeting.AlreadyStarted", "Cannot cancel a meeting that has already started"));

        // Cannot cancel already cancelled meetings
        if (Status == MeetingStatus.Cancelled)
            return Result.Success(); // Idempotent

        Status = MeetingStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(cancellationReason))
        {
            if (cancellationReason.Length > 500)
                return Result.Failure(
                    Error.Validation("Meeting.CancellationReasonTooLong", "Cancellation reason cannot exceed 500 characters"));
            
            CancellationReason = cancellationReason.Trim();
        }

        // Get attendee IDs for the domain event
        var attendeeIds = _attendees.Select(a => a.UserId).ToList();

        RaiseDomainEvent(new MeetingCancelledDomainEvent(Id.Value, attendeeIds));

        return Result.Success();
    }

    public Result RespondToMeeting(Guid userId, AttendeeResponseStatus status)
    {
        // Verify user is an attendee
        var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
        if (attendee is null)
            return Result.Failure(
                Error.Validation("Meeting.NotAnAttendee", "User is not an attendee of this meeting"));

        // Cannot respond to past meetings
        if (EndTime < DateTime.UtcNow)
            return Result.Failure(
                Error.Validation("Meeting.MeetingEnded", "Cannot respond to past meetings"));

        // Cannot be the organizer responding
        if (userId == OrganizerId)
            return Result.Failure(
                Error.Validation("Meeting.OrganizerCannotRespond", "Meeting organizer cannot respond to their own meeting"));

                        // Update response with timestamp
                        attendee.UpdateResponse(status);
        
                        // Need to set RespondedAt - will need to add this property to MeetingAttendee

                        RaiseDomainEvent(new AttendeeRespondedToMeetingDomainEvent(Id.Value, userId, status));

                        return Result.Success();
                    }

                    public bool IsAttendee(Guid userId)
                    {
                        return _attendees.Any(a => a.UserId == userId);
                    }

                    public Result RemoveAttendee(Guid requestingUserId, Guid userIdToRemove)
                    {
                        // Only organizer can remove attendees
                        if (requestingUserId != OrganizerId)
                            return Result.Failure(
                                Error.Forbidden("Meeting.NotOrganizer", "Only the meeting organizer can remove attendees"));

                        if (Status != MeetingStatus.Scheduled)
                            return Result.Failure(
                                Error.Validation("Meeting.CannotRemoveAttendee", "Cannot remove attendees from non-scheduled meetings"));

                        var attendee = _attendees.FirstOrDefault(a => a.UserId == userIdToRemove);
                        if (attendee is null)
                            return Result.Failure(
                                Error.NotFound("Meeting.AttendeeNotFound", "Attendee not found"));

                        _attendees.Remove(attendee);

                        RaiseDomainEvent(new AttendeeRemovedDomainEvent(Id.Value, userIdToRemove));

                        return Result.Success();
                    }

                    public Result UpdateMinutes(Guid requestingUserId, string content)
                    {
                        // Only organizer can update minutes
                        if (requestingUserId != OrganizerId)
                            return Result.Failure(
                                Error.Forbidden("Meeting.NotOrganizer", "Only the meeting organizer can update minutes"));

                        if (Status != MeetingStatus.Completed)
                            return Result.Failure(
                                Error.Validation("Meeting.NotCompleted", "Can only update minutes of completed meetings"));

                        if (DateTime.UtcNow > ActualEndTime?.AddHours(24))
                            return Result.Failure(
                                Error.Validation("Meeting.MinutesUpdateExpired", "Cannot update minutes more than 24 hours after meeting"));

                        Minutes = content;

                        RaiseDomainEvent(new MinutesUpdatedDomainEvent(Id.Value, content));

                        return Result.Success();
                    }
                }

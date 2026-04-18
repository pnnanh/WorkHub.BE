using BuildingBlocks.Domain;
using BuildingBlocks.IntegrationEvents;
using BuildingBlocks.Results;
using BuildingBlocks.Validation;
using Calendar.Domain.Entities;
using Calendar.Domain.Events;
using Calendar.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Calendar.Domain.Aggregates;

public sealed class CalendarEvent : AggregateRoot<CalendarEventId>
{
    private readonly List<EventAttendee> _attendees = new();

    public Guid CreatorId { get; private set; }
    public EventTitle Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTimeRange TimeRange { get; private set; } = null!;
    public EventType EventType { get; private set; }
    public string? Location { get; private set; }
    public bool IsAllDay { get; private set; }
    public IReadOnlyCollection<EventAttendee> Attendees => _attendees.AsReadOnly();

    private CalendarEvent() { } // EF Core

    private CalendarEvent(
        CalendarEventId id,
        Guid creatorId,
        EventTitle title,
        string? description,
        DateTimeRange timeRange,
        EventType eventType,
        string? location,
        bool isAllDay) : base(id)
    {
        CreatorId = creatorId;
        Title = title;
        Description = description;
        TimeRange = timeRange;
        EventType = eventType;
        Location = location;
        IsAllDay = isAllDay;
    }

    public static Result<CalendarEvent> Create(CreateCalendarEventParams parameters, DateTime utcNow)
    {
        var titleResult = EventTitle.Create(parameters.Title);
        if (titleResult.IsFailure)
            return Result<CalendarEvent>.Failure(titleResult.Error);

        var timeRangeResult = DateTimeRange.Create(parameters.StartTime, parameters.EndTime, utcNow);
        if (timeRangeResult.IsFailure)
            return Result<CalendarEvent>.Failure(timeRangeResult.Error);

        var sanitizedDescription = parameters.Description is not null
            ? TextSanitizer.SanitizePlainText(parameters.Description)
            : null;
        var sanitizedLocation = parameters.Location is not null
            ? TextSanitizer.SanitizePlainText(parameters.Location)
            : null;

        var id = CalendarEventId.New();
        var calendarEvent = new CalendarEvent(
            id,
            parameters.CreatorId,
            titleResult.Value,
            sanitizedDescription,
            timeRangeResult.Value,
            parameters.EventType,
            sanitizedLocation,
            parameters.IsAllDay);

        // Add attendees if provided
        if (parameters.AttendeeIds != null && parameters.AttendeeIds.Any())
        {
            foreach (var attendeeId in parameters.AttendeeIds.Distinct())
            {
                if (attendeeId != parameters.CreatorId) // Don't add creator as attendee
                {
                    var attendee = new EventAttendee(
                        Guid.NewGuid(),
                        id.Value,
                        attendeeId,
                        utcNow);
                    calendarEvent._attendees.Add(attendee);
                }
            }
        }

        calendarEvent.RaiseDomainEvent(new CalendarEventCreatedDomainEvent(
            id.Value,
            parameters.CreatorId,
            titleResult.Value.Value,
            parameters.StartTime,
            parameters.EndTime,
            parameters.EventType,
            parameters.AttendeeIds ?? new List<Guid>()));

        calendarEvent.RaiseDomainEvent(new CalendarEventCreatedIntegrationEvent(
            id.Value,
            parameters.CreatorId,
            titleResult.Value.Value,
            parameters.StartTime,
            parameters.EndTime,
            parameters.EventType.ToString(),
            parameters.AttendeeIds ?? new List<Guid>()));

        return Result<CalendarEvent>.Success(calendarEvent);
    }

    public Result Update(
        string title,
        string? description,
        DateTime startTime,
        DateTime endTime,
        string? location,
        bool isAllDay,
        DateTime utcNow)
    {
        var titleResult = EventTitle.Create(title);
        if (titleResult.IsFailure)
            return Result.Failure(titleResult.Error);

        var timeRangeResult = DateTimeRange.Create(startTime, endTime, utcNow);
        if (timeRangeResult.IsFailure)
            return Result.Failure(timeRangeResult.Error);

        Title = titleResult.Value;
        Description = description is not null ? TextSanitizer.SanitizePlainText(description) : null;
        TimeRange = timeRangeResult.Value;
        Location = location is not null ? TextSanitizer.SanitizePlainText(location) : null;
        IsAllDay = isAllDay;

        RaiseDomainEvent(new CalendarEventUpdatedDomainEvent(
            Id.Value,
            title,
            startTime,
            endTime,
            _attendees.Select(a => a.UserId).ToList()));

        RaiseDomainEvent(new CalendarEventUpdatedIntegrationEvent(
            Id.Value,
            title,
            startTime,
            endTime,
            _attendees.Select(a => a.UserId).ToList()));

        return Result.Success();
    }

    public Result AddAttendee(Guid userId, DateTime utcNow)
    {
        if (TimeRange.StartTime < utcNow)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventEventStarted, "Cannot add attendees to past or ongoing events"));

        if (_attendees.Any(a => a.UserId == userId))
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventAttendeeAlreadyExists, "User is already an attendee"));

        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventCreatorAsAttendee, "Creator cannot be added as attendee"));

        var attendee = new EventAttendee(
            Guid.NewGuid(),
            Id.Value,
            userId,
            utcNow);

        _attendees.Add(attendee);

        RaiseDomainEvent(new AttendeeAddedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RemoveAttendee(Guid userId, DateTime utcNow)
    {
        if (TimeRange.StartTime < utcNow)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventEventStarted, "Cannot remove attendees from past or ongoing events"));

        var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
        if (attendee is null)
            return Result.Failure(
                Error.NotFound(ErrorCodes.CalendarEventAttendeeNotFound, "Attendee not found"));

        _attendees.Remove(attendee);

        RaiseDomainEvent(new AttendeeRemovedDomainEvent(Id.Value, userId));

        return Result.Success();
    }

    public Result RespondToEvent(Guid userId, AttendeeResponseStatus status, DateTime utcNow)
    {
        // Verify user is an attendee
        var attendee = _attendees.FirstOrDefault(a => a.UserId == userId);
        if (attendee is null)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventNotAnAttendee, "User is not an attendee of this event"));

        // Cannot respond to past events
        if (TimeRange.EndTime < utcNow)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventEventEnded, "Cannot respond to past events"));

        // Cannot be the creator responding
        if (userId == CreatorId)
            return Result.Failure(
                Error.Validation(ErrorCodes.CalendarEventCreatorCannotRespond, "Event creator cannot respond to their own event"));

        // Update response
        attendee.UpdateResponse(status, utcNow);

        RaiseDomainEvent(new AttendeeRespondedDomainEvent(Id.Value, userId, status));

        return Result.Success();
    }

    public bool HasOverlapWith(DateTimeRange otherRange)
    {
        return TimeRange.OverlapsWith(otherRange);
    }
}

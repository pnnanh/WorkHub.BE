using Calendar.Domain.Aggregates;
using Calendar.Domain.ValueObjects;
using FluentAssertions;
using SharedKernel.Domain.Enums;

namespace UnitTests.Calendar;

public class CalendarEventTests
{
    [Fact(DisplayName = "CAL-P0-01 Event creation enforces EndTime > StartTime")]
    public void Create_ShouldFail_WhenEndTimeIsNotAfterStartTime()
    {
        var now = DateTime.UtcNow;
        var input = new CreateCalendarEventParams(
            CreatorId: Guid.NewGuid(),
            OrganizationId: Guid.NewGuid(),
            Title: "Sprint Planning",
            StartTime: now.AddHours(1),
            EndTime: now.AddHours(1),
            EventType: EventType.Meeting);

        var result = CalendarEvent.Create(input, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DateTimeRange.InvalidRange");
    }

    [Fact(DisplayName = "CAL-P0-05 Creator cannot be added as attendee")]
    public void AddAttendee_ShouldFail_WhenAttendeeIsCreator()
    {
        var creatorId = Guid.NewGuid();
        var calendarEvent = CreateValidEvent(creatorId);

        var result = calendarEvent.AddAttendee(creatorId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.CreatorAsAttendee");
    }

    [Fact(DisplayName = "CAL-P0-04 Add attendee should succeed before event starts")]
    public void AddAttendee_ShouldSucceed_WhenEventNotStarted()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var calendarEvent = CreateValidEvent(creatorId);

        var result = calendarEvent.AddAttendee(attendeeId, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        calendarEvent.Attendees.Should().ContainSingle(a => a.UserId == attendeeId);
    }

    [Fact(DisplayName = "CAL-P0-04 Add attendee should fail for duplicate attendee")]
    public void AddAttendee_ShouldFail_WhenAttendeeAlreadyExists()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var calendarEvent = CreateValidEvent(creatorId);
        calendarEvent.AddAttendee(attendeeId, DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = calendarEvent.AddAttendee(attendeeId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.AttendeeAlreadyExists");
    }

    [Fact(DisplayName = "CAL-P0-04 Cannot add attendees after event starts")]
    public void AddAttendee_ShouldFail_WhenEventAlreadyStarted()
    {
        var creatorId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Live Event",
            StartTime: DateTime.UtcNow.AddMinutes(-1),
            EndTime: DateTime.UtcNow.AddHours(1),
            EventType: EventType.Meeting);

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.AddAttendee(Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.EventStarted");
    }

    [Fact(DisplayName = "CAL-P0-04 Remove attendee should succeed before event starts")]
    public void RemoveAttendee_ShouldSucceed_WhenEventNotStarted()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Planning",
            StartTime: DateTime.UtcNow.AddMinutes(30),
            EndTime: DateTime.UtcNow.AddHours(2),
            EventType: EventType.Meeting,
            AttendeeIds: new List<Guid> { attendeeId });

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.RemoveAttendee(attendeeId, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        calendarEvent.Attendees.Should().BeEmpty();
    }

    [Fact(DisplayName = "CAL-P0-04 Cannot remove attendees after event starts")]
    public void RemoveAttendee_ShouldFail_WhenEventAlreadyStarted()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Live Event",
            StartTime: DateTime.UtcNow.AddMinutes(-1),
            EndTime: DateTime.UtcNow.AddHours(1),
            EventType: EventType.Meeting,
            AttendeeIds: new List<Guid> { attendeeId });

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.RemoveAttendee(attendeeId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.EventStarted");
    }

    [Fact(DisplayName = "CAL-P0-06 RSVP should fail when user is not attendee")]
    public void RespondToEvent_ShouldFail_WhenUserIsNotAttendee()
    {
        var creatorId = Guid.NewGuid();
        var calendarEvent = CreateValidEvent(creatorId);

        var result = calendarEvent.RespondToEvent(Guid.NewGuid(), AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.NotAnAttendee");
    }

    [Fact(DisplayName = "CAL-P0-06 RSVP should fail for creator")]
    public void RespondToEvent_ShouldFail_WhenUserIsCreator()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Design Review",
            StartTime: DateTime.UtcNow.AddMinutes(30),
            EndTime: DateTime.UtcNow.AddHours(2),
            EventType: EventType.Meeting,
            AttendeeIds: new List<Guid> { attendeeId });

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.RespondToEvent(creatorId, AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.NotAnAttendee");
    }

    [Fact(DisplayName = "CAL-P0-06 RSVP should fail after event end")]
    public void RespondToEvent_ShouldFail_WhenEventEnded()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Retro",
            StartTime: DateTime.UtcNow.AddMinutes(-4),
            EndTime: DateTime.UtcNow.AddMinutes(-1),
            EventType: EventType.Meeting,
            AttendeeIds: new List<Guid> { attendeeId });

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.RespondToEvent(attendeeId, AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CalendarEvent.EventEnded");
    }

    [Fact(DisplayName = "CAL-P0-06 RSVP allowed for attendee before event end")]
    public void RespondToEvent_ShouldSucceed_WhenUserIsAttendeeAndEventNotEnded()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Design Review",
            StartTime: DateTime.UtcNow.AddMinutes(30),
            EndTime: DateTime.UtcNow.AddHours(2),
            EventType: EventType.Meeting,
            AttendeeIds: new List<Guid> { attendeeId });

        var calendarEvent = CalendarEvent.Create(input, DateTime.UtcNow).Value;

        var result = calendarEvent.RespondToEvent(attendeeId, AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        calendarEvent.Attendees.Single(a => a.UserId == attendeeId).ResponseStatus.Should().Be(AttendeeResponseStatus.Accepted);
    }

    [Fact(DisplayName = "CAL-P0-02 Overlap detection should detect conflicting ranges")]
    public void HasOverlapWith_ShouldReturnTrue_WhenRangesOverlap()
    {
        var creatorId = Guid.NewGuid();
        var calendarEvent = CreateValidEvent(creatorId);
        var otherRange = DateTimeRange.Create(DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2), DateTime.UtcNow).Value;

        var hasOverlap = calendarEvent.HasOverlapWith(otherRange);

        hasOverlap.Should().BeTrue();
    }

    private static CalendarEvent CreateValidEvent(Guid creatorId)
    {
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: "Sprint Planning",
            StartTime: DateTime.UtcNow.AddMinutes(30),
            EndTime: DateTime.UtcNow.AddHours(3),
            EventType: EventType.Meeting);

        return CalendarEvent.Create(input, DateTime.UtcNow).Value;
    }
}

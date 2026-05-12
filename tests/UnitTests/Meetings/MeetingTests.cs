using FluentAssertions;
using Meetings.Domain.Aggregates;
using Meetings.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace UnitTests.Meetings;

public class MeetingTests
{
    [Fact(DisplayName = "MEET-P0-01 Meeting creation should require valid time range")]
    public void Create_ShouldFail_WhenEndTimeIsNotAfterStartTime()
    {
        var now = DateTime.UtcNow;
        var input = new CreateMeetingParams(
            OrganizerId: Guid.NewGuid(),
            Title: "Weekly",
            StartTime: now.AddHours(2),
            EndTime: now.AddHours(1),
            OrganizationId: Guid.NewGuid(),
            AttendeeIds: new List<Guid> { Guid.NewGuid() });

        var result = Meeting.Create(input, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.InvalidTimeRange");
    }

    [Fact(DisplayName = "MEET-P0-01 Meeting creation should require at least one attendee")]
    public void Create_ShouldFail_WhenNoAttendeeProvided()
    {
        var input = new CreateMeetingParams(
            OrganizerId: Guid.NewGuid(),
            Title: "Weekly",
            StartTime: DateTime.UtcNow.AddHours(2),
            EndTime: DateTime.UtcNow.AddHours(3),
            OrganizationId: Guid.NewGuid(),
            AttendeeIds: new List<Guid>());

        var result = Meeting.Create(input, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.Attendees.Required");
    }

    [Fact(DisplayName = "MEET-P0-03 Only organizer can cancel meeting")]
    public void Cancel_ShouldFail_WhenRequesterIsNotOrganizer()
    {
        var organizerId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddHours(2), DateTime.UtcNow.AddHours(3));

        var result = meeting.Cancel(Guid.NewGuid(), DateTime.UtcNow, "Not organizer");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.NotOrganizer");
    }

    [Fact(DisplayName = "MEET-P0-04 Start is allowed only in plus-minus 5 minute window")]
    public void Start_ShouldFail_WhenOutsideAllowedWindow()
    {
        var organizerId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddMinutes(30), DateTime.UtcNow.AddHours(1));

        var result = meeting.Start(DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.NotStartTime");
    }

    [Fact(DisplayName = "MEET-P0-05 Cancel not allowed after meeting started time")]
    public void Cancel_ShouldFail_WhenNowIsAfterStartTime()
    {
        var organizerId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddHours(1));

        var result = meeting.Cancel(organizerId, DateTime.UtcNow, "Late cancel");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.AlreadyStarted");
    }

    [Fact(DisplayName = "MEET-P0-06 Only organizer can remove attendee")]
    public void RemoveAttendee_ShouldFail_WhenRequesterIsNotOrganizer()
    {
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2), attendeeId);

        var result = meeting.RemoveAttendee(Guid.NewGuid(), attendeeId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.NotOrganizer");
    }

    [Fact(DisplayName = "MEET-P0-06 Remove attendee should fail for non-scheduled meeting")]
    public void RemoveAttendee_ShouldFail_WhenMeetingNotScheduled()
    {
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddMinutes(-4), DateTime.UtcNow.AddHours(1), attendeeId);
        meeting.Start(DateTime.UtcNow);

        var result = meeting.RemoveAttendee(organizerId, attendeeId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.CannotRemoveAttendee");
    }

    [Fact(DisplayName = "MEET-P0-07 Attendee response should fail for non-attendee")]
    public void RespondToMeeting_ShouldFail_WhenUserIsNotAttendee()
    {
        var organizerId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2));

        var result = meeting.RespondToMeeting(Guid.NewGuid(), AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.NotAnAttendee");
    }

    [Fact(DisplayName = "MEET-P0-07 Attendee response should fail for organizer")]
    public void RespondToMeeting_ShouldFail_WhenUserIsOrganizer()
    {
        var organizerId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2), organizerId, Guid.NewGuid());

        var result = meeting.RespondToMeeting(organizerId, AttendeeResponseStatus.Accepted, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Meeting.NotAnAttendee");
    }

    [Fact(DisplayName = "MEET-P0-07 Attendee response should be stored")]
    public void RespondToMeeting_ShouldUpdateResponseStatus_WhenAttendeeExists()
    {
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, DateTime.UtcNow.AddHours(1), DateTime.UtcNow.AddHours(2), attendeeId);

        var result = meeting.RespondToMeeting(attendeeId, AttendeeResponseStatus.Tentative, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        meeting.Attendees.Single(a => a.UserId == attendeeId).ResponseStatus.Should().Be(AttendeeResponseStatus.Tentative);
    }

    private static Meeting CreateMeeting(Guid organizerId, DateTime startTime, DateTime endTime, params Guid[] attendeeIds)
    {
        var effectiveAttendees = attendeeIds.Any() ? attendeeIds.ToList() : new List<Guid> { Guid.NewGuid() };
        var input = new CreateMeetingParams(
            OrganizerId: organizerId,
            Title: "Project Meeting",
            StartTime: startTime,
            EndTime: endTime,
            OrganizationId: Guid.NewGuid(),
            AttendeeIds: effectiveAttendees);

        return Meeting.Create(input, DateTime.UtcNow).Value;
    }
}

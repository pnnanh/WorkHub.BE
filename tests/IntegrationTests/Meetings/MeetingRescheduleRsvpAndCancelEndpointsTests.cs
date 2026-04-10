using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Meetings.Application.Commands.CancelMeeting;
using Meetings.Application.Commands.RescheduleMeeting;
using Meetings.Application.Commands.RespondToMeeting;
using SharedKernel.Domain.Enums;
using System.Net;

namespace IntegrationTests.Meetings;

public class MeetingRescheduleRsvpAndCancelEndpointsTests
{
    [Fact(DisplayName = "MEET-INT-01 Reschedule endpoint returns bad request on time conflict")]
    public async Task RescheduleMeeting_ShouldReturnBadRequest_WhenConflictDetected()
    {
        var meetingId = Guid.NewGuid();
        var newStartTime = DateTime.UtcNow.AddDays(2);
        var newEndTime = newStartTime.AddHours(1);

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            RescheduleMeetingCommand command
                when command.MeetingId == meetingId && command.NewStartTime == newStartTime && command.NewEndTime == newEndTime
                => Result.Failure(Error.Validation("Meeting.TimeConflict", "Meeting overlaps with another event")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsyncCt($"/api/v1/meetings/{meetingId}/reschedule", new
        {
            newStartTime,
            newEndTime
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Meeting.TimeConflict");
    }

    [Fact(DisplayName = "MEET-INT-02 RSVP endpoint dispatches command")]
    public async Task RespondToMeeting_ShouldReturnNoContent()
    {
        var meetingId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            RespondToMeetingCommand command when command.MeetingId == meetingId && command.Response == AttendeeResponseStatus.Accepted
                => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/meetings/{meetingId}/respond", new
        {
            response = AttendeeResponseStatus.Accepted
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "MEET-INT-03 Cancel endpoint rejects invalid mutation")]
    public async Task CancelMeeting_ShouldReturnBadRequest_WhenAlreadyEnded()
    {
        var meetingId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CancelMeetingCommand command when command.MeetingId == meetingId
                => Result.Failure(Error.Validation("Meeting.InvalidState", "Cannot cancel a completed meeting")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsyncCt($"/api/v1/meetings/{meetingId}/cancel", new
        {
            cancellationReason = "Meeting already completed"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Meeting.InvalidState");
    }
}
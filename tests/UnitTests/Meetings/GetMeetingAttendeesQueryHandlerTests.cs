using FluentAssertions;
using Meetings.Application.Queries.GetMeetingAttendees;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using Meetings.Domain.ValueObjects;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace UnitTests.Meetings;

public class GetMeetingAttendeesQueryHandlerTests
{
    [Fact(DisplayName = "MEET-P1-ATT-01 GetMeetingAttendees should map attendee name and email")]
    public async Task Handle_ShouldMapAttendeeIdentityFields()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var meeting = CreateMeeting(organizerId, attendeeId, now);

        var meetingRepository = Substitute.For<IMeetingRepository>();
        meetingRepository.GetByIdAsync(Arg.Any<MeetingId>(), Arg.Any<CancellationToken>())
            .Returns(meeting);

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(organizerId);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(attendeeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                attendeeId,
                "mia.tran@workhub.local",
                "Mia",
                "Tran",
                UserStatus.Active));

        var handler = new GetMeetingAttendeesQueryHandler(
            meetingRepository,
            currentUserService,
            userIdentityIntegrationService);

        var result = await handler.Handle(new GetMeetingAttendeesQuery(meeting.Id.Value), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        result.Value[0].UserId.Should().Be(attendeeId);
        result.Value[0].UserName.Should().Be("Mia Tran");
        result.Value[0].Email.Should().Be("mia.tran@workhub.local");
        result.Value[0].AddedAt.Should().NotBe(default);
    }

    [Fact(DisplayName = "MEET-P1-ATT-02 GetMeetingAttendees should fallback to email when attendee name is empty")]
    public async Task Handle_ShouldFallbackToEmail_WhenDisplayNameEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();

        var meeting = CreateMeeting(organizerId, attendeeId, DateTime.UtcNow);

        var meetingRepository = Substitute.For<IMeetingRepository>();
        meetingRepository.GetByIdAsync(Arg.Any<MeetingId>(), Arg.Any<CancellationToken>())
            .Returns(meeting);

        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(organizerId);

        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        userIdentityIntegrationService.GetByIdAsync(attendeeId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                attendeeId,
                "noname@workhub.local",
                string.Empty,
                string.Empty,
                UserStatus.Active));

        var handler = new GetMeetingAttendeesQueryHandler(
            meetingRepository,
            currentUserService,
            userIdentityIntegrationService);

        var result = await handler.Handle(new GetMeetingAttendeesQuery(meeting.Id.Value), cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().ContainSingle();
        result.Value[0].UserName.Should().Be("noname@workhub.local");
        result.Value[0].Email.Should().Be("noname@workhub.local");
    }

    private static Meeting CreateMeeting(Guid organizerId, Guid attendeeId, DateTime utcNow)
    {
        return Meeting.Create(
            new CreateMeetingParams(
                OrganizerId: organizerId,
                Title: "Attendee Mapping Meeting",
                StartTime: utcNow.AddHours(2),
                EndTime: utcNow.AddHours(3),
                OrganizationId: Guid.NewGuid(),
                AttendeeIds: [attendeeId]),
            utcNow).Value;
    }
}

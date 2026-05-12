using BuildingBlocks.Results;
using FluentAssertions;
using Meetings.Application;
using Meetings.Application.Commands.AddAttendee;
using Meetings.Application.Commands.CreateMeeting;
using Meetings.Application.Commands.RescheduleMeeting;
using Meetings.Domain.Aggregates;
using Meetings.Domain.Repositories;
using Meetings.Domain.ValueObjects;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace UnitTests.Meetings;

public sealed class MeetingSchedulingConflictCommandHandlersTests
{
    [Fact(DisplayName = "MEET-P1-01 Create meeting should fail when attendee has overlapping meeting")]
    public async Task CreateMeeting_ShouldFail_WhenAttendeeHasMeetingOverlap()
    {
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddHours(2);
        var end = start.AddHours(1);

        var meetingRepository = Substitute.For<IMeetingRepository>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        var unitOfWork = Substitute.For<IMeetingsUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var calendarScheduleIntegrationService = Substitute.For<ICalendarScheduleIntegrationService>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        currentUserService.UserId.Returns(organizerId);
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        userIdentityIntegrationService.ExistsAsync(attendeeId, Arg.Any<CancellationToken>()).Returns(true);
        userScheduleLockService.TryAcquireAsync(organizerId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        meetingScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), start, end, null, Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<Guid>(0) == attendeeId);
        calendarScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), start, end, null, Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = new CreateMeetingCommandHandler(
            meetingRepository,
            currentUserService,
            userIdentityIntegrationService,
            unitOfWork,
            dateTimeProvider,
            calendarScheduleIntegrationService,
            meetingScheduleIntegrationService,
            userScheduleLockService,
            CreateOrganizationContext());

        var result = await handler.Handle(
            new CreateMeetingCommand(
                Title: "Planning",
                Description: null,
                StartTime: start,
                EndTime: end,
                OrganizationId: null,
                TeamId: null,
                Location: null,
                MeetingUrl: null,
                AttendeeIds: [attendeeId],
                RequiredAttendees: true),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await meetingRepository.DidNotReceive().AddAsync(Arg.Any<Meeting>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "MEET-P1-02 Reschedule should fail when existing attendee has calendar overlap")]
    public async Task RescheduleMeeting_ShouldFail_WhenAttendeeHasCalendarOverlap()
    {
        var organizerId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, attendeeId, DateTime.UtcNow.AddHours(3), DateTime.UtcNow.AddHours(4));
        var newStart = DateTime.UtcNow.AddHours(5);
        var newEnd = newStart.AddHours(1);

        var meetingRepository = Substitute.For<IMeetingRepository>();
        var unitOfWork = Substitute.For<IMeetingsUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var calendarScheduleIntegrationService = Substitute.For<ICalendarScheduleIntegrationService>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        meetingRepository.GetByIdAsync(MeetingId.From(meeting.Id.Value), Arg.Any<CancellationToken>())
            .Returns(meeting);
        userScheduleLockService.TryAcquireAsync(organizerId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        meetingScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), newStart, newEnd, meeting.Id.Value, Arg.Any<CancellationToken>())
            .Returns(false);
        calendarScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), newStart, newEnd, null, Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<Guid>(0) == attendeeId);

        var handler = new RescheduleMeetingCommandHandler(
            meetingRepository,
            unitOfWork,
            dateTimeProvider,
            calendarScheduleIntegrationService,
            meetingScheduleIntegrationService,
            userScheduleLockService);

        var result = await handler.Handle(
            new RescheduleMeetingCommand(meeting.Id.Value, newStart, newEnd),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await meetingRepository.DidNotReceive().UpdateAsync(Arg.Any<Meeting>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "MEET-P1-03 Add attendee should fail when attendee has calendar overlap")]
    public async Task AddAttendee_ShouldFail_WhenAttendeeHasCalendarOverlap()
    {
        var organizerId = Guid.NewGuid();
        var existingAttendeeId = Guid.NewGuid();
        var newAttendeeId = Guid.NewGuid();
        var meeting = CreateMeeting(organizerId, existingAttendeeId, DateTime.UtcNow.AddHours(2), DateTime.UtcNow.AddHours(3));

        var meetingRepository = Substitute.For<IMeetingRepository>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<IMeetingsUnitOfWork>();
        var calendarScheduleIntegrationService = Substitute.For<ICalendarScheduleIntegrationService>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        currentUserService.UserId.Returns(organizerId);
        meetingRepository.GetByIdAsync(MeetingId.From(meeting.Id.Value), Arg.Any<CancellationToken>())
            .Returns(meeting);
        userScheduleLockService.TryAcquireAsync(newAttendeeId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        meetingScheduleIntegrationService.HasOverlapAsync(newAttendeeId, meeting.StartTime, meeting.EndTime, meeting.Id.Value, Arg.Any<CancellationToken>())
            .Returns(false);
        calendarScheduleIntegrationService.HasOverlapAsync(newAttendeeId, meeting.StartTime, meeting.EndTime, null, Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new AddAttendeeCommandHandler(
            meetingRepository,
            currentUserService,
            unitOfWork,
            calendarScheduleIntegrationService,
            meetingScheduleIntegrationService,
            userScheduleLockService);

        var result = await handler.Handle(
            new AddAttendeeCommand(meeting.Id.Value, newAttendeeId, IsRequired: true),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await meetingRepository.DidNotReceive().UpdateAsync(Arg.Any<Meeting>(), Arg.Any<CancellationToken>());
    }

    private static Meeting CreateMeeting(Guid organizerId, Guid attendeeId, DateTime startTime, DateTime endTime)
    {
        var createResult = Meeting.Create(
            new CreateMeetingParams(
                OrganizerId: organizerId,
                Title: "Project Sync",
                StartTime: startTime,
                EndTime: endTime,
                OrganizationId: Guid.NewGuid(),
                AttendeeIds: [attendeeId],
                RequiredAttendees: true),
            DateTime.UtcNow);

        createResult.IsSuccess.Should().BeTrue();
        return createResult.Value;
    }

    private sealed class TestScheduleLock : IAsyncDisposable
    {
        public static readonly TestScheduleLock Instance = new();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private static IOrganizationContext CreateOrganizationContext()
    {
        var ctx = NSubstitute.Substitute.For<IOrganizationContext>();
        ctx.OrganizationId.Returns(Guid.NewGuid());
        ctx.HasOrganizationContext.Returns(true);
        return ctx;
    }
}

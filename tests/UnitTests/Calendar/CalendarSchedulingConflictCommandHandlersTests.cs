using BuildingBlocks.Results;
using Calendar.Application;
using Calendar.Application.Commands.AddAttendee;
using Calendar.Application.Commands.CreateEvent;
using Calendar.Application.Commands.UpdateEvent;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using CalendarEventId = Calendar.Domain.Aggregates.CalendarEventId;

namespace UnitTests.Calendar;

public sealed class CalendarSchedulingConflictCommandHandlersTests
{
    [Fact(DisplayName = "CAL-P1-01 Create event should fail when attendee has overlapping meeting")]
    public async Task CreateEvent_ShouldFail_WhenAttendeeHasMeetingOverlap()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddHours(2);
        var end = start.AddHours(1);

        var calendarEventRepository = Substitute.For<ICalendarEventRepository>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        var unitOfWork = Substitute.For<ICalendarUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        currentUserService.UserId.Returns(creatorId);
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        userScheduleLockService.TryAcquireAsync(creatorId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        calendarEventRepository.HasOverlapAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateTimeRange>(),
                null,
                Arg.Any<CancellationToken>())
            .Returns(false);
        meetingScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), start, end, null, Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<Guid>(0) == attendeeId);

        var handler = new CreateEventCommandHandler(
            calendarEventRepository,
            currentUserService,
            unitOfWork,
            dateTimeProvider,
            meetingScheduleIntegrationService,
            userScheduleLockService,
            CreateOrganizationContext());

        var result = await handler.Handle(
            new CreateEventCommand(
                Title: "Cross-team Review",
                Description: null,
                StartTime: start,
                EndTime: end,
                EventType: EventType.Meeting,
                Location: null,
                IsAllDay: false,
                AttendeeIds: [attendeeId]),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await calendarEventRepository.DidNotReceive().AddAsync(Arg.Any<CalendarEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "CAL-P1-02 Update event should fail when existing attendee has overlapping meeting")]
    public async Task UpdateEvent_ShouldFail_WhenExistingAttendeeHasMeetingOverlap()
    {
        var creatorId = Guid.NewGuid();
        var attendeeId = Guid.NewGuid();
        var existingEvent = CreateCalendarEvent(creatorId, attendeeId, DateTime.UtcNow.AddHours(4), DateTime.UtcNow.AddHours(5));
        var updatedStart = DateTime.UtcNow.AddHours(6);
        var updatedEnd = updatedStart.AddHours(1);

        var calendarEventRepository = Substitute.For<ICalendarEventRepository>();
        var unitOfWork = Substitute.For<ICalendarUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        calendarEventRepository.GetByIdAsync(CalendarEventId.From(existingEvent.Id.Value), Arg.Any<CancellationToken>())
            .Returns(existingEvent);
        userScheduleLockService.TryAcquireAsync(creatorId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        calendarEventRepository.HasOverlapAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateTimeRange>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
            .Returns(false);
        meetingScheduleIntegrationService.HasOverlapAsync(Arg.Any<Guid>(), updatedStart, updatedEnd, null, Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<Guid>(0) == attendeeId);

        var handler = new UpdateEventCommandHandler(
            calendarEventRepository,
            unitOfWork,
            dateTimeProvider,
            meetingScheduleIntegrationService,
            userScheduleLockService);

        var result = await handler.Handle(
            new UpdateEventCommand(
                EventId: existingEvent.Id.Value,
                Title: "Cross-team Review (Updated)",
                Description: null,
                StartTime: updatedStart,
                EndTime: updatedEnd,
                Location: null,
                IsAllDay: false),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await calendarEventRepository.DidNotReceive().UpdateAsync(Arg.Any<CalendarEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "CAL-P1-03 Add attendee should fail when attendee has overlapping meeting")]
    public async Task AddAttendee_ShouldFail_WhenAttendeeHasMeetingOverlap()
    {
        var creatorId = Guid.NewGuid();
        var newAttendeeId = Guid.NewGuid();
        var calendarEvent = CreateCalendarEvent(creatorId, Guid.NewGuid(), DateTime.UtcNow.AddHours(2), DateTime.UtcNow.AddHours(3));

        var calendarEventRepository = Substitute.For<ICalendarEventRepository>();
        var unitOfWork = Substitute.For<ICalendarUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        var meetingScheduleIntegrationService = Substitute.For<IMeetingScheduleIntegrationService>();
        var calendarScheduleIntegrationService = Substitute.For<ICalendarScheduleIntegrationService>();
        var userScheduleLockService = Substitute.For<IUserScheduleLockService>();

        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);
        calendarEventRepository.GetByIdAsync(CalendarEventId.From(calendarEvent.Id.Value), Arg.Any<CancellationToken>())
            .Returns(calendarEvent);
        userScheduleLockService.TryAcquireAsync(newAttendeeId, Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(TestScheduleLock.Instance);
        meetingScheduleIntegrationService.HasOverlapAsync(newAttendeeId, calendarEvent.TimeRange.StartTime, calendarEvent.TimeRange.EndTime, null, Arg.Any<CancellationToken>())
            .Returns(true);
        calendarScheduleIntegrationService.HasOverlapAsync(newAttendeeId, calendarEvent.TimeRange.StartTime, calendarEvent.TimeRange.EndTime, calendarEvent.Id.Value, Arg.Any<CancellationToken>())
            .Returns(false);

        var handler = new global::Calendar.Application.Commands.AddAttendee.AddAttendeeCommandHandler(
            calendarEventRepository,
            unitOfWork,
            dateTimeProvider,
            meetingScheduleIntegrationService,
            calendarScheduleIntegrationService,
            userScheduleLockService);

        var result = await handler.Handle(
            new global::Calendar.Application.Commands.AddAttendee.AddAttendeeCommand(calendarEvent.Id.Value, newAttendeeId),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.CalendarEventOverlap);
        await calendarEventRepository.DidNotReceive().UpdateAsync(Arg.Any<CalendarEvent>(), Arg.Any<CancellationToken>());
    }

    private static CalendarEvent CreateCalendarEvent(Guid creatorId, Guid attendeeId, DateTime startTime, DateTime endTime)
    {
        var result = CalendarEvent.Create(
            new CreateCalendarEventParams(
                CreatorId: creatorId,
                OrganizationId: Guid.NewGuid(),
                Title: "Architecture Sync",
                StartTime: startTime,
                EndTime: endTime,
                EventType: EventType.Meeting,
                AttendeeIds: [attendeeId]),
            DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        return result.Value;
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

using BuildingBlocks.Results;
using Calendar.Application;
using Calendar.Application.Commands.MarkLeave;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using FluentAssertions;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace UnitTests.Calendar;

public class MarkLeaveCommandHandlerTests
{
    [Fact(DisplayName = "CAL-P1-04 MarkLeave should fail when user is not authenticated")]
    public async Task Handle_ShouldFail_WhenUserNotAuthenticated()
    {
        var repository = Substitute.For<ICalendarEventRepository>();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns((Guid?)null);

        var unitOfWork = Substitute.For<ICalendarUnitOfWork>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(DateTime.UtcNow);

        var handler = new MarkLeaveCommandHandler(repository, currentUserService, unitOfWork, dateTimeProvider, CreateOrganizationContext());

        var result = await handler.Handle(
            new MarkLeaveCommand(DateTime.UtcNow.Date, DateTime.UtcNow.Date, LeaveType.Annual),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.UserNotAuthenticated);
        await repository.DidNotReceive().AddAsync(Arg.Any<CalendarEvent>(), Arg.Any<CancellationToken>());
        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "CAL-P1-05 MarkLeave should create all-day leave event with normalized day boundaries")]
    public async Task Handle_ShouldCreateAllDayLeaveEvent_WithNormalizedBounds()
    {
        var repository = Substitute.For<ICalendarEventRepository>();
        CalendarEvent? addedEvent = null;
        repository
            .AddAsync(Arg.Any<CalendarEvent>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                addedEvent = ci.Arg<CalendarEvent>();
                return Task.CompletedTask;
            });

        var currentUserId = Guid.NewGuid();
        var currentUserService = Substitute.For<ICurrentUserService>();
        currentUserService.UserId.Returns(currentUserId);

        var unitOfWork = Substitute.For<ICalendarUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(1);

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(new DateTime(2026, 4, 10, 8, 0, 0, DateTimeKind.Utc));

        var handler = new MarkLeaveCommandHandler(repository, currentUserService, unitOfWork, dateTimeProvider, CreateOrganizationContext());

        var result = await handler.Handle(
            new MarkLeaveCommand(
                new DateTime(2026, 4, 14, 15, 30, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 16, 9, 15, 0, DateTimeKind.Utc),
                LeaveType.Sick),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        addedEvent.Should().NotBeNull();
        addedEvent!.CreatorId.Should().Be(currentUserId);
        addedEvent.IsAllDay.Should().BeTrue();
        addedEvent.EventType.Should().Be(EventType.Leave);
        addedEvent.TimeRange.StartTime.Should().Be(new DateTime(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc));
        addedEvent.TimeRange.EndTime.Should().Be(new DateTime(2026, 4, 16, 23, 59, 59, DateTimeKind.Utc));
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static IOrganizationContext CreateOrganizationContext()
    {
        var ctx = Substitute.For<IOrganizationContext>();
        ctx.OrganizationId.Returns(Guid.NewGuid());
        ctx.HasOrganizationContext.Returns(true);
        return ctx;
    }
}
using Calendar.Application.Queries.CheckConflict;
using Calendar.Application.Queries.GetAvailability;
using Calendar.Domain.Aggregates;
using Calendar.Domain.Repositories;
using Calendar.Domain.ValueObjects;
using NSubstitute;
using SharedKernel.Application;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace UnitTests.Calendar;

public class CalendarQueryHandlersTests
{
    [Fact(DisplayName = "CAL-P1-01 CheckConflict should return conflicts for overlapping events")]
    public async Task CheckConflict_ShouldReturnConflicts_WhenOverlapExists()
    {
        var userId = Guid.NewGuid();
        var eventStart = new DateTime(2026, 4, 14, 10, 0, 0, DateTimeKind.Utc);
        var overlap = CreateEvent(userId, "Overlap", eventStart, eventStart.AddHours(1));

        var repository = new InMemoryCalendarRepository
        {
            OverlappingEvents = new List<CalendarEvent> { overlap }
        };

        var handler = new CheckConflictQueryHandler(repository, new FixedDateTimeProvider(eventStart.AddDays(-1)), MockCurrentUser(userId));

        var result = await handler.Handle(new CheckConflictQuery(
            userId,
            eventStart.AddMinutes(30),
            eventStart.AddHours(2)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.HasConflict);
        Assert.Single(result.Value.ConflictingEvents);
        Assert.Equal("Overlap", result.Value.ConflictingEvents[0].Title);
    }

    [Fact(DisplayName = "CAL-P1-02 CheckConflict should fail for invalid range")]
    public async Task CheckConflict_ShouldFail_WhenRangeInvalid()
    {
        var userId = Guid.NewGuid();
        var start = new DateTime(2026, 4, 14, 10, 0, 0, DateTimeKind.Utc);

        var handler = new CheckConflictQueryHandler(new InMemoryCalendarRepository(), new FixedDateTimeProvider(start), MockCurrentUser(userId));

        var result = await handler.Handle(new CheckConflictQuery(userId, start, start), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("DateTimeRange.InvalidRange", result.Error.Code);
    }

    [Fact(DisplayName = "CAL-P1-03 GetAvailability should include busy slots and free slots")]
    public async Task GetAvailability_ShouldReturnBusyAndFreeSlots()
    {
        var userId = Guid.NewGuid();
        var day = new DateTime(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc); // Tuesday
        var busyStart = new DateTime(2026, 4, 14, 10, 0, 0, DateTimeKind.Utc);
        var busyEnd = new DateTime(2026, 4, 14, 11, 0, 0, DateTimeKind.Utc);

        var repository = new InMemoryCalendarRepository
        {
            UserEvents = new List<CalendarEvent>
            {
                CreateEvent(userId, "Busy", busyStart, busyEnd)
            }
        };

        var handler = new GetAvailabilityQueryHandler(repository, MockCurrentUser(userId));

        var result = await handler.Handle(new GetAvailabilityQuery(userId, day, day.AddHours(23)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value, slot => !slot.IsAvailable && slot.StartTime == busyStart && slot.EndTime == busyEnd);
        Assert.Contains(result.Value, slot => slot.IsAvailable);
    }

    [Fact(DisplayName = "CAL-P1-06 CheckConflict should not report conflict when ranges only touch at boundary")]
    public async Task CheckConflict_ShouldNotReport_WhenRangesOnlyTouchBoundary()
    {
        var userId = Guid.NewGuid();
        var existingStart = new DateTime(2026, 4, 14, 10, 0, 0, DateTimeKind.Utc);
        var existingEnd = new DateTime(2026, 4, 14, 11, 0, 0, DateTimeKind.Utc);

        var repository = new InMemoryCalendarRepository
        {
            OverlapSourceEvents = new List<CalendarEvent>
            {
                CreateEvent(userId, "Existing", existingStart, existingEnd)
            },
            UseRangeFilteringForOverlap = true
        };

        var handler = new CheckConflictQueryHandler(repository, new FixedDateTimeProvider(existingStart.AddDays(-1)), MockCurrentUser(userId));

        var result = await handler.Handle(
            new CheckConflictQuery(userId, existingEnd, existingEnd.AddHours(1)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.HasConflict);
        Assert.Empty(result.Value.ConflictingEvents);
    }

    [Fact(DisplayName = "CAL-P1-07 GetAvailability should skip weekend and clip cross-day busy intervals to working hours")]
    public async Task GetAvailability_ShouldSkipWeekend_AndClipCrossDayIntervals()
    {
        var userId = Guid.NewGuid();
        var friday = new DateTime(2026, 4, 17, 0, 0, 0, DateTimeKind.Utc);
        var monday = new DateTime(2026, 4, 20, 0, 0, 0, DateTimeKind.Utc);

        var repository = new InMemoryCalendarRepository
        {
            UserEvents = new List<CalendarEvent>
            {
                CreateEvent(
                    userId,
                    "CrossDay",
                    new DateTime(2026, 4, 17, 17, 0, 0, DateTimeKind.Utc),
                    new DateTime(2026, 4, 20, 10, 0, 0, DateTimeKind.Utc))
            }
        };

        var handler = new GetAvailabilityQueryHandler(repository, MockCurrentUser(userId));

        var result = await handler.Handle(new GetAvailabilityQuery(userId, friday, monday), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value, s => s.StartTime.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        Assert.Contains(result.Value, s => !s.IsAvailable && s.StartTime == new DateTime(2026, 4, 17, 17, 0, 0, DateTimeKind.Utc) && s.EndTime == new DateTime(2026, 4, 17, 18, 0, 0, DateTimeKind.Utc));
        Assert.Contains(result.Value, s => !s.IsAvailable && s.StartTime == new DateTime(2026, 4, 20, 9, 0, 0, DateTimeKind.Utc) && s.EndTime == new DateTime(2026, 4, 20, 10, 0, 0, DateTimeKind.Utc));
    }

    [Fact(DisplayName = "CAL-P1-08 GetAvailability should ignore events fully outside working hours")]
    public async Task GetAvailability_ShouldIgnoreOutsideWorkHoursEvents()
    {
        var userId = Guid.NewGuid();
        var day = new DateTime(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc);

        var repository = new InMemoryCalendarRepository
        {
            UserEvents = new List<CalendarEvent>
            {
                CreateEvent(userId, "Early", new DateTime(2026, 4, 14, 6, 0, 0, DateTimeKind.Utc), new DateTime(2026, 4, 14, 8, 0, 0, DateTimeKind.Utc)),
                CreateEvent(userId, "Late", new DateTime(2026, 4, 14, 19, 0, 0, DateTimeKind.Utc), new DateTime(2026, 4, 14, 20, 0, 0, DateTimeKind.Utc))
            }
        };

        var handler = new GetAvailabilityQueryHandler(repository, MockCurrentUser(userId));

        var result = await handler.Handle(new GetAvailabilityQuery(userId, day, day.AddHours(23)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value);
        Assert.True(result.Value[0].IsAvailable);
        Assert.Equal(new DateTime(2026, 4, 14, 9, 0, 0, DateTimeKind.Utc), result.Value[0].StartTime);
        Assert.Equal(new DateTime(2026, 4, 14, 18, 0, 0, DateTimeKind.Utc), result.Value[0].EndTime);
    }

    [Fact(DisplayName = "CAL-P1-09 GetAvailability should drop free slot shorter than 15 minutes")]
    public async Task GetAvailability_ShouldDropShortTailFreeSlot()
    {
        var userId = Guid.NewGuid();
        var day = new DateTime(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc);

        var repository = new InMemoryCalendarRepository
        {
            UserEvents = new List<CalendarEvent>
            {
                CreateEvent(userId, "AlmostAllDay", new DateTime(2026, 4, 14, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 4, 14, 17, 50, 0, DateTimeKind.Utc))
            }
        };

        var handler = new GetAvailabilityQueryHandler(repository, MockCurrentUser(userId));

        var result = await handler.Handle(new GetAvailabilityQuery(userId, day, day.AddHours(23)), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value, s => !s.IsAvailable && s.StartTime == new DateTime(2026, 4, 14, 9, 0, 0, DateTimeKind.Utc) && s.EndTime == new DateTime(2026, 4, 14, 17, 50, 0, DateTimeKind.Utc));
        Assert.DoesNotContain(result.Value, s => s.IsAvailable && s.StartTime == new DateTime(2026, 4, 14, 17, 50, 0, DateTimeKind.Utc));
    }

    private static CalendarEvent CreateEvent(Guid creatorId, string title, DateTime start, DateTime end)
    {
        var input = new CreateCalendarEventParams(
            CreatorId: creatorId,
            OrganizationId: Guid.NewGuid(),
            Title: title,
            StartTime: start,
            EndTime: end,
            EventType: EventType.Meeting,
            Description: null,
            Location: null,
            IsAllDay: false,
            AttendeeIds: null);

        return CalendarEvent.Create(input, start.AddDays(-1)).Value;
    }

    private sealed class InMemoryCalendarRepository : ICalendarEventRepository
    {
        public List<CalendarEvent> UserEvents { get; set; } = new();
        public List<CalendarEvent> OverlappingEvents { get; set; } = new();
        public List<CalendarEvent> OverlapSourceEvents { get; set; } = new();
        public bool UseRangeFilteringForOverlap { get; set; }

        public Task<CalendarEvent?> GetByIdAsync(CalendarEventId id, CancellationToken cancellationToken = default)
            => Task.FromResult<CalendarEvent?>(null);

        public Task<List<CalendarEvent>> GetByUserIdAsync(Guid userId, DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
            => Task.FromResult(UserEvents);

        public Task<List<CalendarEvent>> GetOverlappingEventsAsync(Guid userId, DateTimeRange timeRange, CancellationToken cancellationToken = default)
        {
            if (!UseRangeFilteringForOverlap)
                return Task.FromResult(OverlappingEvents);

            var overlaps = OverlapSourceEvents
                .Where(e => e.CreatorId == userId && e.TimeRange.StartTime < timeRange.EndTime && e.TimeRange.EndTime > timeRange.StartTime)
                .ToList();

            return Task.FromResult(overlaps);
        }

        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<bool> HasOverlapAsync(Guid userId, DateTimeRange timeRange, Guid? excludeEventId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }

    private sealed class FixedDateTimeProvider : IDateTimeProvider
    {
        public FixedDateTimeProvider(DateTime utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTime UtcNow { get; }
        public DateTime Now => UtcNow.ToLocalTime();
        public DateOnly Today => DateOnly.FromDateTime(UtcNow);
    }

    private static ICurrentUserService MockCurrentUser(Guid userId)
    {
        var mock = Substitute.For<ICurrentUserService>();
        mock.UserId.Returns(userId);
        mock.IsAuthenticated.Returns(true);
        return mock;
    }
}

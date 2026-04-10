using BuildingBlocks.Results;
using Calendar.Application.Queries.CheckConflict;
using Calendar.Application.Queries.GetAvailability;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;

namespace IntegrationTests.Calendar;

public class CalendarAvailabilityAndConflictEndpointsTests
{
    [Fact(DisplayName = "CAL-INT-01 Conflict check endpoint dispatches query")]
    public async Task CheckConflict_ShouldReturnOk()
    {
        var userId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var startTime = DateTime.UtcNow.AddDays(1);
        var endTime = startTime.AddHours(1);

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CheckConflictQuery query when query.UserId == userId && query.StartTime == startTime && query.EndTime == endTime
                => Result<ConflictCheckResult>.Success(new ConflictCheckResult(
                    HasConflict: true,
                    ConflictingEvents: new List<ConflictingEventDto>
                    {
                        new(
                            EventId: eventId,
                            Title: "Sprint planning",
                            StartTime: startTime,
                            EndTime: endTime)
                    })),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.GetAsyncCt(
            $"/api/v1/calendar/conflict-check?userId={userId}&startTime={Uri.EscapeDataString(startTime.ToString("O"))}&endTime={Uri.EscapeDataString(endTime.ToString("O"))}");

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("hasConflict");
        body.Should().Contain("conflictingEvents");
    }

    [Fact(DisplayName = "CAL-INT-02 Availability endpoint dispatches query")]
    public async Task GetAvailability_ShouldReturnOk()
    {
        var userId = Guid.NewGuid();
        var startDate = DateTime.UtcNow.Date.AddDays(1);
        var endDate = startDate.AddDays(1);

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            GetAvailabilityQuery query when query.UserId == userId && query.StartDate == startDate && query.EndDate == endDate
                => Result<List<AvailabilitySlotDto>>.Success(new List<AvailabilitySlotDto>
                {
                    new(
                        StartTime: startDate.AddHours(9),
                        EndTime: startDate.AddHours(10),
                        IsAvailable: true)
                }),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.GetAsyncCt(
            $"/api/v1/calendar/availability?userId={userId}&startDate={Uri.EscapeDataString(startDate.ToString("O"))}&endDate={Uri.EscapeDataString(endDate.ToString("O"))}");

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("isAvailable");
    }
}
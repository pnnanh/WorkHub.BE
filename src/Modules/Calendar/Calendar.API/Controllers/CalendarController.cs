using System;
using System.Collections.Generic;
using BuildingBlocks.Api;
using BuildingBlocks.Results;
using Calendar.API.Requests;
using Calendar.Application.Commands.AddAttendee;
using Calendar.Application.Commands.CancelOccurrence;
using Calendar.Application.Commands.CancelRecurringSeries;
using Calendar.Application.Commands.CreateEvent;
using Calendar.Application.Commands.DeleteEvent;
using Calendar.Application.Commands.MarkLeave;
using Calendar.Application.Commands.RemoveAttendee;
using Calendar.Application.Commands.RespondToEvent;
using Calendar.Application.Commands.UpdateEvent;
using Calendar.Application.Queries.CheckConflict;
using Calendar.Application.Queries.GetAvailability;
using Calendar.Application.Queries.GetCalendar;
using Calendar.Application.Queries.GetEventAttendees;
using Calendar.Application.Queries.GetEventDetails;
using Calendar.Application.Queries.SuggestMeetingTimes;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Controllers;

[ApiController]
[Route("api/v1/calendar")]
[Authorize]
public sealed class CalendarController : ControllerBase
{
    private readonly IRequestSender _sender;

    public CalendarController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost("events")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> CreateEvent([FromBody] CreateEventRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateEventCommand(
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.EventType,
            request.Location,
            request.IsAllDay,
            request.AttendeeIds,
            request.TimeZoneId,
            request.Recurrence);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetEventDetails), new { id = value }, value));
    }

    [HttpGet("events/{id:guid}")]
    [Authorize(Policy = Permissions.CalendarRead)]
    public async Task<IActionResult> GetEventDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEventDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("events/{id:guid}")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> UpdateEvent(Guid id, [FromBody] UpdateEventRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateEventCommand(
            id,
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.IsAllDay);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("events/{id:guid}")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> DeleteEvent(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteEventCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("events/{id:guid}/attendees")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> AddAttendee(Guid id, [FromBody] AddAttendeeRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAttendeeCommand(id, request.UserId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("events/{id:guid}/attendees/{userId:guid}")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> RemoveAttendee(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var command = new RemoveAttendeeCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet]
    [Authorize(Policy = Permissions.CalendarRead)]
    public async Task<IActionResult> GetCalendar(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken cancellationToken)
    {
        var query = new GetCalendarQuery(startDate, endDate);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("suggest-times")]
    [Authorize(Policy = Permissions.CalendarRead)]
    public async Task<IActionResult> SuggestMeetingTimes(
        [FromQuery] List<Guid> attendeeIds,
        [FromQuery] int durationMinutes,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken cancellationToken)
    {
        var query = new SuggestMeetingTimesQuery(attendeeIds, durationMinutes, startDate, endDate);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("leave")]
    [Authorize(Policy = Permissions.CalendarManage)]
    public async Task<IActionResult> MarkLeave([FromBody] MarkLeaveRequest request, CancellationToken cancellationToken)
    {
        var command = new MarkLeaveCommand(
            request.StartDate,
            request.EndDate,
            request.LeaveType);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetEventDetails), new { id = value }, value));
    }

    [HttpPut("events/{id:guid}/respond")]
    [Authorize(Policy = Permissions.CalendarRead)]
    public async Task<IActionResult> RespondToEvent(Guid id, [FromBody] RespondToEventRequest request, CancellationToken cancellationToken)
    {
        var command = new RespondToEventCommand(id, request.Response);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("events/{id:guid}/attendees")]
        [Authorize(Policy = Permissions.CalendarRead)]
        public async Task<IActionResult> GetEventAttendees(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetEventAttendeesQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpGet("conflict-check")]
        [Authorize(Policy = Permissions.CalendarRead)]
        public async Task<IActionResult> CheckConflict(
            [FromQuery] Guid userId,
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            CancellationToken cancellationToken)
        {
            var query = new CheckConflictQuery(userId, startTime, endTime);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpGet("availability")]
        [Authorize(Policy = Permissions.CalendarRead)]
        public async Task<IActionResult> GetAvailability(
            [FromQuery] Guid userId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            CancellationToken cancellationToken)
        {
            var query = new GetAvailabilityQuery(userId, startDate, endDate);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        // L-6: Cancel a single occurrence of a recurring event.
        // POST is used (not DELETE) because DELETE+body is stripped by some proxies (RFC 7231 §4.3.5).
        [HttpPost("events/{id:guid}/occurrences/cancel")]
        [Authorize(Policy = Permissions.CalendarManage)]
        public async Task<IActionResult> CancelOccurrence(
            Guid id,
            [FromBody] CancelOccurrenceRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CancelOccurrenceCommand(id, request.OccurrenceStartUtc);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        // L-6: Cancel all future occurrences (the entire series)
        [HttpDelete("events/{id:guid}/series")]
        [Authorize(Policy = Permissions.CalendarManage)]
        public async Task<IActionResult> CancelSeries(Guid id, CancellationToken cancellationToken)
        {
            var command = new CancelRecurringSeriesCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }
    }

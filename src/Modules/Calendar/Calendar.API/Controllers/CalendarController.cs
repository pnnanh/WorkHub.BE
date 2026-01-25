using System;
using System.Collections.Generic;
using Calendar.API.Requests;
using Calendar.Application.Commands.AddAttendee;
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
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Controllers;

[ApiController]
[Route("api/v1/calendar")]
[Authorize]
public sealed class CalendarController : ControllerBase
{
    private readonly ISender _sender;

    public CalendarController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("events")]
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
            request.AttendeeIds);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetEventDetails), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("events/{id:guid}")]
    public async Task<IActionResult> GetEventDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetEventDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpPut("events/{id:guid}")]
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

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("events/{id:guid}")]
    public async Task<IActionResult> DeleteEvent(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteEventCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("events/{id:guid}/attendees")]
    public async Task<IActionResult> AddAttendee(Guid id, [FromBody] AddAttendeeRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAttendeeCommand(id, request.UserId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("events/{id:guid}/attendees/{userId:guid}")]
    public async Task<IActionResult> RemoveAttendee(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var command = new RemoveAttendeeCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> GetCalendar(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken cancellationToken)
    {
        var query = new GetCalendarQuery(startDate, endDate);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("suggest-times")]
    public async Task<IActionResult> SuggestMeetingTimes(
        [FromQuery] List<Guid> attendeeIds,
        [FromQuery] int durationMinutes,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        CancellationToken cancellationToken)
    {
        var query = new SuggestMeetingTimesQuery(attendeeIds, durationMinutes, startDate, endDate);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("leave")]
    public async Task<IActionResult> MarkLeave([FromBody] MarkLeaveRequest request, CancellationToken cancellationToken)
    {
        var command = new MarkLeaveCommand(
            request.StartDate,
            request.EndDate,
            request.LeaveType);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetEventDetails), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpPut("events/{id:guid}/respond")]
    public async Task<IActionResult> RespondToEvent(Guid id, [FromBody] RespondToEventRequest request, CancellationToken cancellationToken)
    {
        var command = new RespondToEventCommand(id, request.Response);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("events/{id:guid}/attendees")]
        public async Task<IActionResult> GetEventAttendees(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetEventAttendeesQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("conflict-check")]
        public async Task<IActionResult> CheckConflict(
            [FromQuery] Guid userId,
            [FromQuery] DateTime startTime,
            [FromQuery] DateTime endTime,
            CancellationToken cancellationToken)
        {
            var query = new CheckConflictQuery(userId, startTime, endTime);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("availability")]
        public async Task<IActionResult> GetAvailability(
            [FromQuery] Guid userId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            CancellationToken cancellationToken)
        {
            var query = new GetAvailabilityQuery(userId, startDate, endDate);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }
    }

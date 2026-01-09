using MediatR;
using Meetings.Application.Commands.AddAgendaItem;
using Meetings.Application.Commands.AddAttendee;
using Meetings.Application.Commands.AddMinutes;
using Meetings.Application.Commands.CreateMeeting;
using Meetings.Application.Commands.EndMeeting;
using Meetings.Application.Commands.RescheduleMeeting;
using Meetings.Application.Commands.StartMeeting;
using Meetings.Application.Queries.GetMeetingDetails;
using Meetings.Application.Queries.ListMeetings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;

namespace Meetings.API.Controllers;

[ApiController]
[Route("api/meetings")]
[Authorize]
public sealed class MeetingsController : ControllerBase
{
    private readonly ISender _sender;

    public MeetingsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    public async Task<IActionResult> CreateMeeting([FromBody] CreateMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateMeetingCommand(
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.MeetingUrl,
            request.AttendeeIds,
            request.RequiredAttendees);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetMeetingDetails), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetMeetingDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMeetingDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpPut("{id:guid}/reschedule")]
    public async Task<IActionResult> RescheduleMeeting(Guid id, [FromBody] RescheduleMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new RescheduleMeetingCommand(id, request.NewStartTime, request.NewEndTime);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/start")]
    public async Task<IActionResult> StartMeeting(Guid id, CancellationToken cancellationToken)
    {
        var command = new StartMeetingCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/end")]
    public async Task<IActionResult> EndMeeting(Guid id, CancellationToken cancellationToken)
    {
        var command = new EndMeetingCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/attendees")]
    public async Task<IActionResult> AddAttendee(Guid id, [FromBody] AddAttendeeRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAttendeeCommand(id, request.UserId, request.IsRequired);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/agenda")]
    public async Task<IActionResult> AddAgendaItem(Guid id, [FromBody] AddAgendaItemRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAgendaItemCommand(id, request.Title, request.Description, request.DurationMinutes);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/minutes")]
    public async Task<IActionResult> AddMinutes(Guid id, [FromBody] AddMinutesRequest request, CancellationToken cancellationToken)
    {
        var actionItems = request.ActionItems?
            .Select(a => new ActionItemRequest(a.Description, a.AssignedToId, a.DueDate))
            .ToList();

        var command = new AddMinutesCommand(id, request.Content, actionItems);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> ListMeetings(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] MeetingStatus? status,
        CancellationToken cancellationToken)
    {
        var query = new ListMeetingsQuery(startDate, endDate, status);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }
}

// Request DTOs
public record CreateMeetingRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    string? Location,
    string? MeetingUrl,
    List<Guid>? AttendeeIds,
    bool RequiredAttendees);

public record RescheduleMeetingRequest(
    DateTime NewStartTime,
    DateTime NewEndTime);

public record AddAttendeeRequest(
    Guid UserId,
    bool IsRequired);

public record AddAgendaItemRequest(
    string Title,
    string? Description,
    int DurationMinutes);

public record ActionItemDto(
    string Description,
    Guid? AssignedToId,
    DateTime? DueDate);

public record AddMinutesRequest(
    string Content,
    List<ActionItemDto>? ActionItems);

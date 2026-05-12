using BuildingBlocks.Api;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Meetings.API.Requests;
using Meetings.Application.Commands.AddAgendaItem;
using Meetings.Application.Commands.AddAttendee;

using Meetings.Application.Commands.AddMinutes;
using Meetings.Application.Commands.CancelMeeting;
using Meetings.Application.Commands.CreateMeeting;
using Meetings.Application.Commands.DeleteAgendaItem;
using Meetings.Application.Commands.EndMeeting;
using Meetings.Application.Commands.RemoveAttendee;
using Meetings.Application.Commands.RescheduleMeeting;
using Meetings.Application.Commands.RespondToMeeting;
using Meetings.Application.Commands.StartMeeting;
using Meetings.Application.Commands.UpdateAgendaItem;
using Meetings.Application.Commands.UpdateMeeting;
using Meetings.Application.Commands.UpdateMinutes;
using Meetings.Application.Queries.GetMeetingAgenda;
using Meetings.Application.Queries.GetMeetingAttendees;
using Meetings.Application.Queries.GetMeetingDetails;
using Meetings.Application.Queries.GetUpcomingMeetings;
using Meetings.Application.Queries.ListMeetings;
using Meetings.Application.Queries.SearchMeetings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Domain.Enums;

namespace Meetings.API.Controllers;

[ApiController]
[Route("api/v1/meetings")]
[Authorize]
public sealed class MeetingsController : ControllerBase
{
    private readonly IRequestSender _sender;

    public MeetingsController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = Permissions.MeetingCreate)]
    public async Task<IActionResult> CreateMeeting([FromBody] CreateMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateMeetingCommand(
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.OrganizationId,
            request.TeamId,
            request.Location,
            request.MeetingUrl,
            request.AttendeeIds,
            request.RequiredAttendees);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetMeetingDetails), new { id = value }, value));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.MeetingRead)]
    public async Task<IActionResult> GetMeetingDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetMeetingDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}/reschedule")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> RescheduleMeeting(Guid id, [FromBody] RescheduleMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new RescheduleMeetingCommand(id, request.NewStartTime, request.NewEndTime);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/start")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> StartMeeting(Guid id, CancellationToken cancellationToken)
    {
        var command = new StartMeetingCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/end")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> EndMeeting(Guid id, CancellationToken cancellationToken)
    {
        var command = new EndMeetingCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/attendees")]
    [Authorize(Policy = Permissions.MeetingManageAttendees)]
    public async Task<IActionResult> AddAttendee(Guid id, [FromBody] AddAttendeeRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAttendeeCommand(id, request.UserId, request.IsRequired);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/agenda")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> AddAgendaItem(Guid id, [FromBody] AddAgendaItemRequest request, CancellationToken cancellationToken)
    {
        var command = new AddAgendaItemCommand(id, request.Title, request.Description, request.DurationMinutes);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/minutes")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> AddMinutes(Guid id, [FromBody] AddMinutesRequest request, CancellationToken cancellationToken)
    {
        var actionItems = request.ActionItems?
            .Select(a => new Meetings.Application.Commands.AddMinutes.ActionItemRequest(a.Description, a.AssignedToId, a.DueDate))
            .ToList();

        var command = new AddMinutesCommand(id, request.Content, actionItems);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet]
    [Authorize(Policy = Permissions.MeetingRead)]
    public async Task<IActionResult> ListMeetings(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] MeetingStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new ListMeetingsQuery(startDate, endDate, status, pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}/respond")]
    [Authorize(Policy = Permissions.MeetingRead)]
    public async Task<IActionResult> RespondToMeeting(Guid id, [FromBody] RespondToMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new RespondToMeetingCommand(id, request.Response);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> CancelMeeting(Guid id, [FromBody] CancelMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new CancelMeetingCommand(id, request.CancellationReason);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/agenda/{agendaItemId:guid}")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> UpdateAgendaItem(
        Guid id,
        Guid agendaItemId,
        [FromBody] UpdateAgendaItemRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateAgendaItemCommand(
            id,
            agendaItemId,
            request.Title,
            request.Description,
            request.DurationMinutes);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/agenda/{agendaItemId:guid}")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> DeleteAgendaItem(
        Guid id,
        Guid agendaItemId,
        CancellationToken cancellationToken)
    {
        var command = new DeleteAgendaItemCommand(id, agendaItemId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("search")]
    [Authorize(Policy = Permissions.MeetingRead)]
    public async Task<IActionResult> SearchMeetings(
        [FromQuery] SearchMeetingsRequest request,
        CancellationToken cancellationToken)
    {
        var query = new SearchMeetingsQuery(
            request.OrganizationId,
            request.TeamId,
            request.Status,
            request.StartDateFrom,
            request.StartDateTo,
            request.SearchTerm,
            request.PageNumber > 0 ? request.PageNumber : 1,
            request.PageSize > 0 ? request.PageSize : 20);

        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("upcoming")]
    [Authorize(Policy = Permissions.MeetingRead)]
    public async Task<IActionResult> GetUpcomingMeetings(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid? userId,
        [FromQuery] int daysAhead,
        CancellationToken cancellationToken)
    {
        var query = new GetUpcomingMeetingsQuery(organizationId, userId, daysAhead > 0 ? daysAhead : 7);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpDelete("{id:guid}/attendees/{userId:guid}")]
        public async Task<IActionResult> RemoveAttendee(
            Guid id,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var command = new RemoveAttendeeCommand(id, userId);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpPut("{id:guid}/minutes")]
        [Authorize(Policy = Permissions.MeetingUpdate)]
        public async Task<IActionResult> UpdateMinutes(
            Guid id,
            [FromBody] UpdateMinutesRequest request,
            CancellationToken cancellationToken)
        {
            var command = new UpdateMinutesCommand(id, request.Content);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpGet("{id:guid}/attendees")]
        [Authorize(Policy = Permissions.MeetingRead)]
        public async Task<IActionResult> GetMeetingAttendees(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetMeetingAttendeesQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpGet("{id:guid}/agenda")]
        [Authorize(Policy = Permissions.MeetingRead)]
        public async Task<IActionResult> GetMeetingAgenda(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetMeetingAgendaQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.MeetingUpdate)]
    public async Task<IActionResult> UpdateMeeting(Guid id, [FromBody] UpdateMeetingRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateMeetingCommand(
            id,
            request.Title,
            request.Description,
            request.StartTime,
            request.EndTime,
            request.Location,
            request.MeetingUrl);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }
}


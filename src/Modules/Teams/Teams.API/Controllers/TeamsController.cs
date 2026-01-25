using BuildingBlocks.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Teams.Application.Commands.AddTeamMember;
using Teams.Application.Commands.ArchiveTeam;
using Teams.Application.Commands.CreateTeam;
using Teams.Application.Commands.RemoveTeamMember;
using Teams.Application.Commands.TransferLead;
using Teams.Application.Commands.UnarchiveTeam;
using Teams.Application.Commands.UpdateTeam;
using Teams.Application.Queries.GetTeamDetails;
using Teams.Application.Queries.GetTeamMembers;
using Teams.Application.Queries.GetTeamStatistics;
using Teams.Application.Queries.ListTeams;
using Teams.Application.Queries.SearchTeams;

namespace Teams.API.Controllers;

[ApiController]
[Route("api/v1/teams")]
[Authorize]
public sealed class TeamsController : ControllerBase
{
    private readonly ISender _sender;

    public TeamsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTeam(
        [FromBody] CreateTeamCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTeam), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TeamDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTeam(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetTeamDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTeam(
        Guid id,
        [FromBody] UpdateTeamCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return BadRequest("Team ID mismatch");

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedList<TeamListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListTeams(
        [FromQuery] Guid? organizationId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new ListTeamsQuery(organizationId, pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/members")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddTeamMemberCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return BadRequest("Team ID mismatch");

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveTeamMemberCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/lead")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransferLead(
        Guid id,
        [FromBody] TransferLeadCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return BadRequest("Team ID mismatch");

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}/members")]
    [ProducesResponseType(typeof(PagedList<TeamMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMembers(
        Guid id,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new GetTeamMembersQuery(id, pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveTeam(
        Guid id,
        CancellationToken cancellationToken)
    {
        var command = new ArchiveTeamCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}/statistics")]
        [ProducesResponseType(typeof(TeamStatisticsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTeamStatistics(
            Guid id,
            CancellationToken cancellationToken)
        {
            var query = new GetTeamStatisticsQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("search")]
        [ProducesResponseType(typeof(SearchTeamsResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> SearchTeams(
            [FromQuery] Guid organizationId,
            [FromQuery] string? searchTerm,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var query = new SearchTeamsQuery(organizationId, searchTerm, pageNumber, pageSize);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpPut("{id:guid}/unarchive")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UnarchiveTeam(
            Guid id,
            CancellationToken cancellationToken)
        {
            var command = new UnarchiveTeamCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }
    }

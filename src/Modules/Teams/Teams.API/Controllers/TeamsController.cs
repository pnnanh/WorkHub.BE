using BuildingBlocks.Api;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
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
    private readonly IRequestSender _sender;

    public TeamsController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [Authorize(Policy = Permissions.TeamManageMembers)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTeam(
        [FromBody] CreateTeamCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetTeam), new { id = value }, value));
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

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.TeamManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTeam(
        Guid id,
        [FromBody] UpdateTeamCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.TeamIdMismatch, "Team ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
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

        return result.ToActionResult(Ok);
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Policy = Permissions.TeamManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddTeamMemberCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.TeamIdMismatch, "Team ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [Authorize(Policy = Permissions.TeamManageMembers)]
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

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/lead")]
    [Authorize(Policy = Permissions.TeamManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransferLead(
        Guid id,
        [FromBody] TransferLeadCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.TeamId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.TeamIdMismatch, "Team ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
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

        return result.ToActionResult(Ok);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.TeamManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveTeam(
        Guid id,
        CancellationToken cancellationToken)
    {
        var command = new ArchiveTeamCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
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

            return result.ToActionResult(Ok);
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

            return result.ToActionResult(Ok);
        }

        [HttpPut("{id:guid}/unarchive")]
        [Authorize(Policy = Permissions.TeamManageMembers)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UnarchiveTeam(
            Guid id,
            CancellationToken cancellationToken)
        {
            var command = new UnarchiveTeamCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }
    }


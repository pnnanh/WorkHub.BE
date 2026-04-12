using BuildingBlocks.Api;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using Organization.API.Requests;
using Organization.Application.Commands.AddMember;
using Organization.Application.Commands.AcceptInvitation;
using Organization.Application.Commands.ArchiveOrganization;
using Organization.Application.Commands.BulkInviteMembers;
using Organization.Application.Commands.CancelInvitation;
using Organization.Application.Commands.CreateOrganization;
using Organization.Application.Commands.DeclineInvitation;
using Organization.Application.Commands.InviteUser;
using Organization.Application.Commands.RemoveMember;
using Organization.Application.Commands.ResendInvitation;
using Organization.Application.Commands.TransferOwnership;
using Organization.Application.Commands.UpdateMemberRole;
using Organization.Application.Commands.UpdateOrganization;
using Organization.Application.Queries.GetOrganizationDetails;
using Organization.Application.Queries.GetOrganizationStatistics;
using Organization.Application.Queries.GetPendingInvitations;
using Organization.Application.Queries.ListMembers;
using Organization.Application.Queries.ListOrganizations;

namespace Organization.API.Controllers;

[ApiController]
[Route("api/v1/organizations")]
[Authorize]
public sealed class OrganizationController : ControllerBase
{
    private readonly IRequestSender _sender;

    public OrganizationController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateOrganization(
        [FromBody] CreateOrganizationCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetOrganization), new { id = value }, value));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrganizationDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrganization(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetOrganizationDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrganization(
        Guid id,
        [FromBody] UpdateOrganizationCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.OrganizationId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.OrganizationIdMismatch, "Organization ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedList<OrganizationListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListOrganizations(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new ListOrganizationsQuery(pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Policy = Permissions.OrganizationManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddMemberCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.OrganizationId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.OrganizationIdMismatch, "Organization ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [Authorize(Policy = Permissions.OrganizationManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveMemberCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/members/{userId:guid}/role")]
    [Authorize(Policy = Permissions.OrganizationManageMembers)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMemberRole(
        Guid id,
        Guid userId,
        [FromBody] UpdateMemberRoleCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.OrganizationId || userId != command.UserId)
            return ResultExtensions.ToProblemDetails(Error.Validation(ErrorCodes.OrganizationIdMismatch, "ID mismatch"));

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("{id:guid}/members")]
    [ProducesResponseType(typeof(PagedList<OrganizationMemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMembers(
        Guid id,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new ListMembersQuery(id, pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ArchiveOrganization(
        Guid id,
        CancellationToken cancellationToken)
    {
        var command = new ArchiveOrganizationCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/transfer-ownership")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransferOwnership(
        Guid id,
        [FromBody] TransferOwnershipRequest request,
        CancellationToken cancellationToken)
    {
        var command = new TransferOwnershipCommand(id, request.NewOwnerId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/invite")]
    [Authorize(Policy = Permissions.OrganizationManageMembers)]
    [ProducesResponseType(typeof(BulkInviteResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BulkInviteMembers(
        Guid id,
        [FromBody] BulkInviteMembersRequest request,
        CancellationToken cancellationToken)
    {
        var command = new BulkInviteMembersCommand(id, request.EmailAddresses, request.Role);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("{id:guid}/invitations")]
    [Authorize(Policy = Permissions.OrganizationManageMembers)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> InviteUser(
        Guid id,
        [FromBody] InviteUserRequest request,
        CancellationToken cancellationToken)
    {
        var command = new InviteUserCommand(id, request.Email, request.Role);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => Ok(value));
    }

    [HttpGet("{id:guid}/statistics")]
    [ProducesResponseType(typeof(OrganizationStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrganizationStatistics(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetOrganizationStatisticsQuery(id);
                var result = await _sender.Send(query, cancellationToken);

                return result.ToActionResult(Ok);
            }

            [HttpGet("{id:guid}/invitations")]
            [ProducesResponseType(typeof(PendingInvitationsResult), StatusCodes.Status200OK)]
            [ProducesResponseType(StatusCodes.Status404NotFound)]
            public async Task<IActionResult> GetPendingInvitations(
                Guid id,
                [FromQuery] int pageNumber = 1,
                [FromQuery] int pageSize = 20,
                CancellationToken cancellationToken = default)
            {
                var query = new GetPendingInvitationsQuery(id, pageNumber, pageSize);
                var result = await _sender.Send(query, cancellationToken);

                return result.ToActionResult(Ok);
            }

            [HttpDelete("{id:guid}/invitations/{invitationId:guid}")]
            [Authorize(Policy = Permissions.OrganizationManageMembers)]
            [ProducesResponseType(StatusCodes.Status204NoContent)]
            [ProducesResponseType(StatusCodes.Status400BadRequest)]
            [ProducesResponseType(StatusCodes.Status404NotFound)]
            public async Task<IActionResult> CancelInvitation(
                Guid id,
                Guid invitationId,
                CancellationToken cancellationToken)
            {
                var command = new CancelInvitationCommand(id, invitationId);
                var result = await _sender.Send(command, cancellationToken);

                return result.ToActionResult(NoContent());
            }

            [HttpPost("{id:guid}/invitations/{invitationId:guid}/resend")]
            [Authorize(Policy = Permissions.OrganizationManageMembers)]
            [ProducesResponseType(StatusCodes.Status200OK)]
            [ProducesResponseType(StatusCodes.Status400BadRequest)]
            [ProducesResponseType(StatusCodes.Status404NotFound)]
            public async Task<IActionResult> ResendInvitation(
                Guid id,
                Guid invitationId,
                CancellationToken cancellationToken)
            {
                var command = new ResendInvitationCommand(id, invitationId);
                var result = await _sender.Send(command, cancellationToken);

                return result.ToActionResult(NoContent());
            }

            [HttpPost("{id:guid}/invitations/{invitationId:guid}/accept")]
            [ProducesResponseType(StatusCodes.Status204NoContent)]
            [ProducesResponseType(StatusCodes.Status400BadRequest)]
            [ProducesResponseType(StatusCodes.Status404NotFound)]
            public async Task<IActionResult> AcceptInvitation(
                Guid id,
                Guid invitationId,
                CancellationToken cancellationToken)
            {
                var command = new AcceptInvitationCommand(id, invitationId);
                var result = await _sender.Send(command, cancellationToken);

                return result.ToActionResult(NoContent());
            }

            [HttpPost("{id:guid}/invitations/{invitationId:guid}/decline")]
            [ProducesResponseType(StatusCodes.Status204NoContent)]
            [ProducesResponseType(StatusCodes.Status400BadRequest)]
            [ProducesResponseType(StatusCodes.Status404NotFound)]
            public async Task<IActionResult> DeclineInvitation(
                Guid id,
                Guid invitationId,
                CancellationToken cancellationToken)
            {
                var command = new DeclineInvitationCommand(id, invitationId);
                var result = await _sender.Send(command, cancellationToken);

                return result.ToActionResult(NoContent());
            }
        }


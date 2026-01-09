using BuildingBlocks.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Users.Application.Commands.ActivateUser;
using Users.Application.Commands.DeactivateUser;
using Users.Application.Commands.UpdateProfile;
using Users.Application.Queries.GetUserProfile;
using Users.Application.Queries.ListUsers;

namespace Users.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Get user profile by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserProfile(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetUserProfileQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(new { error = result.Error.Code, message = result.Error.Message });
    }

    /// <summary>
    /// Update user profile
    /// </summary>
    [HttpPut("{id:guid}/profile")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile(
        Guid id,
        [FromBody] UpdateProfileCommand command,
        CancellationToken cancellationToken)
    {
        // Ensure the ID matches
        if (id != command.UserId)
            return BadRequest(new { error = "User.IdMismatch", message = "User ID in URL does not match request body" });

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { message = "Profile updated successfully" })
            : result.Error.Type == BuildingBlocks.Result.ErrorType.NotFound
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
    }

    /// <summary>
    /// Deactivate user
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(
        Guid id,
        [FromBody] DeactivateUserCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.UserId)
            return BadRequest(new { error = "User.IdMismatch", message = "User ID in URL does not match request body" });

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { message = "User deactivated successfully" })
            : result.Error.Type == BuildingBlocks.Result.ErrorType.NotFound
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
    }

    /// <summary>
    /// Activate user (Admin only)
    /// </summary>
    [HttpPut("{id:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateUser(Guid id, CancellationToken cancellationToken)
    {
        var command = new ActivateUserCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? Ok(new { message = "User activated successfully" })
            : result.Error.Type == BuildingBlocks.Result.ErrorType.NotFound
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
    }

    /// <summary>
    /// List users with pagination and filtering
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedList<UserListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? statusFilter = null,
        CancellationToken cancellationToken = default)
    {
        var query = new ListUsersQuery(pageNumber, pageSize, searchTerm, statusFilter);
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result);
    }
}

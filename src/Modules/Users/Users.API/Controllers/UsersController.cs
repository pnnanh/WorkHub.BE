using BuildingBlocks.Api;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Users.API.Requests;
using Users.Application.Commands.ActivateUser;
using Users.Application.Commands.DeactivateUser;
using Users.Application.Commands.SuspendUser;
using Users.Application.Commands.UpdateProfile;
using Users.Application.Commands.UpdateUserPreferences;
using Users.Application.Queries.GetCurrentUser;
using Users.Application.Queries.GetUserPermissions;
using Users.Application.Queries.GetUserPreferences;
using Users.Application.Queries.GetUserProfile;
using Users.Application.Queries.SearchUsers;
using WorkHub.Users.Application.Queries.ListUsers;

namespace Users.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IRequestSender _sender;
    private readonly ICurrentUserService _currentUserService;

    public UsersController(IRequestSender sender, ICurrentUserService currentUserService)
    {
        _sender = sender;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Get the roles and effective permissions for the authenticated user.
    /// Intended for client-side authorization hints (do not use as a sole enforcement gate).
    /// </summary>
    [HttpGet("me/permissions")]
    [ProducesResponseType(typeof(UserPermissionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyPermissions(CancellationToken cancellationToken)
    {
        var query = new GetUserPermissionsQuery();
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    /// <summary>
    /// Get current authenticated user profile
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var query = new GetCurrentUserQuery();
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    /// <summary>
    /// Get user profile by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserProfile(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetUserProfileQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    /// <summary>
    /// Update user profile
    /// </summary>
    [HttpPut("{id:guid}/profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile(
        Guid id,
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateProfileCommand(id, request.FirstName, request.LastName, request.PhoneNumber, request.Avatar, request.Bio);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// Deactivate user
    /// </summary>
    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = Permissions.UserManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateUser(
        Guid id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] DeactivateUserRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new DeactivateUserCommand(id, request?.Reason ?? string.Empty);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// Activate user (Admin only)
    /// </summary>
    [HttpPut("{id:guid}/activate")]
    [Authorize(Policy = Permissions.UserManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActivateUser(Guid id, CancellationToken cancellationToken)
    {
        var command = new ActivateUserCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// Suspend user (Admin only)
    /// </summary>
    [HttpPut("{id:guid}/suspend")]
    [Authorize(Policy = Permissions.UserManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SuspendUser(
        Guid id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] SuspendUserRequest? request,
        CancellationToken cancellationToken)
    {
        var command = new SuspendUserCommand(id, request?.Reason);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// List users with pagination and optional filtering
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedList<UserListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = new ListUsersQuery 
        { 
            PageNumber = pageNumber, 
            PageSize = pageSize,
            SearchTerm = searchTerm,
            Status = status
        };
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Search users
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(SearchUsersResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? searchTerm,
        [FromQuery] Guid? organizationId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = new SearchUsersQuery(searchTerm, organizationId, pageNumber, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    /// <summary>
    /// Update user preferences
    /// </summary>
    [HttpPut("preferences")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] UpdateUserPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new UpdateUserPreferencesCommand(
            userId,
            request.Theme,
            request.Language,
            request.TimeZone,
            request.EmailDigest,
            request.DateFormat);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// Get user preferences
    /// </summary>
    [HttpGet("{id:guid}/preferences")]
    [ProducesResponseType(typeof(UserPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreferences(
        Guid id,
        CancellationToken cancellationToken)
    {
        var query = new GetUserPreferencesQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }
}


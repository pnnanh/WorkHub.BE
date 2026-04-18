using BuildingBlocks.Api;
using BBError = BuildingBlocks.Results.Error;
using BBErrorCodes = BuildingBlocks.Results.ErrorCodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/admin/feature-flags")]
[Authorize]
public sealed class AdminFeatureFlagsController : ControllerBase
{
    private readonly IFeatureFlagService _featureFlagService;
    private readonly ICurrentUserService _currentUserService;

    public AdminFeatureFlagsController(
        IFeatureFlagService featureFlagService,
        ICurrentUserService currentUserService)
    {
        _featureFlagService = featureFlagService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(Roles.Owner))
        {
            return ResultExtensions.ToProblemDetails(
                BBError.Forbidden(BBErrorCodes.AuthForbidden, "Only owners can manage feature flags."));
        }

        var flags = await _featureFlagService.GetAllAsync(cancellationToken);
        return Ok(flags);
    }

    [HttpGet("{featureName}")]
    public async Task<IActionResult> GetByName(string featureName, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(Roles.Owner))
        {
            return ResultExtensions.ToProblemDetails(
                BBError.Forbidden(BBErrorCodes.AuthForbidden, "Only owners can manage feature flags."));
        }

        var enabled = await _featureFlagService.IsEnabledAsync(featureName, cancellationToken);
        return Ok(new FeatureFlagItem(featureName, enabled));
    }

    [HttpPut("{featureName}")]
    public async Task<IActionResult> Set(
        string featureName,
        [FromBody] SetFeatureFlagRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(Roles.Owner))
        {
            return ResultExtensions.ToProblemDetails(
                BBError.Forbidden(BBErrorCodes.AuthForbidden, "Only owners can manage feature flags."));
        }

        await _featureFlagService.SetAsync(featureName, request.IsEnabled, cancellationToken);
        return NoContent();
    }

    public sealed record SetFeatureFlagRequest(bool IsEnabled);

    public sealed record FeatureFlagItem(string Name, bool IsEnabled);
}

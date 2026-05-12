using BuildingBlocks.Api;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Infrastructure.Outbox.Admin.Commands.AcknowledgeDeadLetter;
using Infrastructure.Outbox.Admin.Commands.RetryDeadLetter;
using Infrastructure.Outbox.Admin.Commands.StartDeadLetterRetryOperation;
using Infrastructure.Outbox.Admin.Queries.GetDeadLetterRetryOperation;
using Infrastructure.Outbox.Admin.Queries.ListDeadLetters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Error = BuildingBlocks.Results.Error;
using ErrorCodes = BuildingBlocks.Results.ErrorCodes;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/admin/outbox/dead-letters")]
[Authorize]
public sealed class AdminOutboxDeadLettersController : ControllerBase
{
    private readonly IRequestSender _sender;
    private readonly ICurrentUserService _currentUserService;

    public AdminOutboxDeadLettersController(
        IRequestSender sender,
        ICurrentUserService currentUserService)
    {
        _sender = sender;
        _currentUserService = currentUserService;
    }

    private IActionResult? RequireOwner() =>
        _currentUserService.IsInRole(Roles.Owner)
            ? null
            : ResultExtensions.ToProblemDetails(
                Error.Forbidden(ErrorCodes.AuthForbidden, "Only owners can manage outbox dead letters."));

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (RequireOwner() is { } forbidden) return forbidden;

        var result = await _sender.Send(
            new ListDeadLettersQuery(pageNumber, pageSize),
            cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("{id:long}/retry")]
    public async Task<IActionResult> Retry(long id, CancellationToken cancellationToken = default)
    {
        if (RequireOwner() is { } forbidden) return forbidden;

        var result = await _sender.Send(new RetryDeadLetterCommand(id), cancellationToken);
        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Acknowledge(long id, CancellationToken cancellationToken = default)
    {
        if (RequireOwner() is { } forbidden) return forbidden;

        var result = await _sender.Send(new AcknowledgeDeadLetterCommand(id), cancellationToken);
        return result.ToActionResult(NoContent());
    }

    [HttpPost("retry-operations")]
    public async Task<IActionResult> StartRetryOperation(
        [FromBody] StartRetryOperationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (RequireOwner() is { } forbidden) return forbidden;

        var result = await _sender.Send(
            new StartDeadLetterRetryOperationCommand(
                request.TenantId,
                request.BatchSize,
                request.MaxConcurrency),
            cancellationToken);

        return result.ToActionResult(operationId => Ok(new { operationId }));
    }

    [HttpGet("retry-operations/{operationId:guid}")]
    public async Task<IActionResult> GetRetryOperation(
        Guid operationId,
        CancellationToken cancellationToken = default)
    {
        if (RequireOwner() is { } forbidden) return forbidden;

        var result = await _sender.Send(
            new GetDeadLetterRetryOperationQuery(operationId),
            cancellationToken);

        return result.ToActionResult(Ok);
    }

    public sealed record StartRetryOperationRequest(
        Guid? TenantId,
        int BatchSize = 200,
        int MaxConcurrency = 4);
}

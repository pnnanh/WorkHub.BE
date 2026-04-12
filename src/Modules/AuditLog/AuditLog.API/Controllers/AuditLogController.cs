using AuditLog.API.Requests;
using AuditLog.Application.Commands.LogAction;
using AuditLog.Application.Queries.ExportAuditLogs;
using AuditLog.Application.Queries.GetEntityAudit;
using AuditLog.Application.Queries.GetUserActivity;
using AuditLog.Application.Queries.SearchAuditLogs;
using BuildingBlocks.Api;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Domain.Enums;
using AuditLog.API.Responses;

namespace AuditLog.API.Controllers;

[ApiController]
[Route("api/v1/audit")]
[Authorize]
public sealed class AuditLogController : ControllerBase
{
    private readonly IRequestSender _sender;

    public AuditLogController(IRequestSender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    public async Task<IActionResult> LogAction(
        [FromBody] LogActionRequest request,
        CancellationToken cancellationToken)
    {
        var command = new LogActionCommand(
            request.UserId,
            request.UserEmail,
            request.Action,
            request.EntityType,
            request.EntityId,
            request.OldValues,
            request.NewValues,
            request.IpAddress,
            request.UserAgent,
            request.AdditionalData);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => Ok(new AuditLogCreatedResponse(value)));
    }

    [HttpGet("entities/{type}/{id:guid}")]
    public async Task<IActionResult> GetEntityAudit(
        string type,
        Guid id,
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new GetEntityAuditQuery(type, id, pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("users/{userId:guid}/activity")]
    public async Task<IActionResult> GetUserActivity(
        Guid userId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUserActivityQuery(userId, startDate, endDate, pageSize, pageNumber);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchAuditLogs(
        [FromQuery] Guid? userId,
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] AuditAction? action,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int pageSize = 50,
        [FromQuery] int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        var query = new SearchAuditLogsQuery(
            userId,
            entityType,
            entityId,
            action,
            startDate,
            endDate,
            pageSize,
            pageNumber);

        var result = await _sender.Send(query, cancellationToken);

                return result.ToActionResult(Ok);
            }

            [HttpGet("export")]
            public async Task<IActionResult> ExportAuditLogs(
                [FromQuery] Guid? userId,
                [FromQuery] string? entityType,
                [FromQuery] Guid? entityId,
                [FromQuery] AuditAction? action,
                [FromQuery] DateTime? startDate,
                [FromQuery] DateTime? endDate,
                [FromQuery] string format = "json",
                CancellationToken cancellationToken = default)
            {
                var query = new ExportAuditLogsQuery(
                    userId,
                    entityType,
                    entityId,
                    action,
                    startDate,
                    endDate,
                    format);

                var result = await _sender.Send(query, cancellationToken);

                if (result.IsFailure)
                    return ResultExtensions.ToProblemDetails(result.Error);

                return File(result.Value.Data, result.Value.ContentType, result.Value.FileName);
            }
        }

        // Request DTO
public record LogActionRequest(
    Guid UserId,
    string UserEmail,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    string? AdditionalData);


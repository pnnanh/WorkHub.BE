using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace AuditLog.Application.Queries.ExportAuditLogs;

internal sealed class ExportAuditLogsQueryHandler
    : IQueryHandler<ExportAuditLogsQuery, Result<ExportAuditLogsResult>>
{
    private const int MaxExportRows = 10000;

    private readonly IAuditLogReadStore _readStore;
    private readonly ILogger<ExportAuditLogsQueryHandler> _logger;

    public ExportAuditLogsQueryHandler(
        IAuditLogReadStore readStore,
        ILogger<ExportAuditLogsQueryHandler> logger)
    {
        _readStore = readStore;
        _logger = logger;
    }

    public async Task<Result<ExportAuditLogsResult>> Handle(
        ExportAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _readStore.SearchAsync(
            request.UserId,
            request.EntityType,
            request.EntityId,
            request.Action,
            request.StartDate,
            request.EndDate,
            MaxExportRows,
            1,
            cancellationToken);

        if (dtos.Count >= MaxExportRows)
        {
            _logger.LogWarning(
                "AuditLog export reached the {Limit}-row cap for query (UserId={UserId}, EntityType={EntityType}). " +
                "Results are truncated. Consider narrowing the date range or filters.",
                MaxExportRows, request.UserId, request.EntityType);
        }

        byte[] data;
        string contentType;
        string fileName;
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");

        if (request.Format.Equals("csv", StringComparison.OrdinalIgnoreCase))
        {
            data = GenerateCsv(dtos);
            contentType = "text/csv";
            fileName = $"audit_logs_{timestamp}.csv";
        }
        else
        {
            data = GenerateJson(dtos);
            contentType = "application/json";
            fileName = $"audit_logs_{timestamp}.json";
        }

        return Result<ExportAuditLogsResult>.Success(
            new ExportAuditLogsResult(data, contentType, fileName));
    }

    private static byte[] GenerateCsv(List<AuditLogDto> logs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,UserId,UserEmail,Action,EntityType,EntityId,Timestamp,IpAddress,UserAgent");

        foreach (var log in logs)
        {
            sb.AppendLine($"{log.Id},{log.UserId},{EscapeCsv(log.UserEmail)},{log.Action},{EscapeCsv(log.EntityType)},{log.EntityId},{log.Timestamp:O},{EscapeCsv(log.IpAddress)},{EscapeCsv(log.UserAgent)}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static byte[] GenerateJson(List<AuditLogDto> logs)
    {
        var json = JsonSerializer.Serialize(logs, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        return Encoding.UTF8.GetBytes(json);
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}

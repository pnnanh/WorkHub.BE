using AuditLog.Application.DTOs;
using AuditLog.Domain.Repositories;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using System.Text;
using System.Text.Json;

namespace AuditLog.Application.Queries.ExportAuditLogs;

internal sealed class ExportAuditLogsQueryHandler
    : IQueryHandler<ExportAuditLogsQuery, Result<ExportAuditLogsResult>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    public ExportAuditLogsQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<Result<ExportAuditLogsResult>> Handle(
        ExportAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        // Fetch all matching audit logs (no pagination for export)
        var auditLogs = await _auditLogRepository.SearchAsync(
            request.UserId,
            request.EntityType,
            request.EntityId,
            request.Action,
            request.StartDate,
            request.EndDate,
            10000, // Max export limit
            1,
            cancellationToken);

        var dtos = auditLogs.Select(a => new AuditLogDto(
            a.Id.Value,
            a.UserId,
            a.UserEmail,
            a.Action,
            a.EntityType,
            a.EntityId,
            a.OldValues,
            a.NewValues,
            a.IpAddress,
            a.UserAgent,
            a.Timestamp,
            a.AdditionalData
        )).ToList();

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

using AuditLog.Application.DTOs;
using AuditLog.Application.ReadStores;
using AuditLog.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Domain.Enums;

namespace AuditLog.Infrastructure.ReadStores;

public sealed class AuditLogReadStore : IAuditLogReadStore
{
    private readonly AuditLogDbContext _context;

    public AuditLogReadStore(AuditLogDbContext context)
    {
        _context = context;
    }

    public async Task<List<AuditLogDto>> SearchAsync(
        Guid? userId,
        string? entityType,
        Guid? entityId,
        AuditAction? action,
        DateTime? startDate,
        DateTime? endDate,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(a => a.EntityType == entityType);

        if (entityId.HasValue)
            query = query.Where(a => a.EntityId == entityId.Value);

        if (action.HasValue)
            query = query.Where(a => a.Action == action.Value);

        if (startDate.HasValue)
            query = query.Where(a => a.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.Timestamp <= endDate.Value);

        return await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto(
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
                a.AdditionalData))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AuditLogDto>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto(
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
                a.AdditionalData))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AuditLogDto>> GetByUserAsync(
        Guid userId,
        DateTime? startDate,
        DateTime? endDate,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .Where(a => a.UserId == userId);

        if (startDate.HasValue)
            query = query.Where(a => a.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.Timestamp <= endDate.Value);

        return await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto(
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
                a.AdditionalData))
            .ToListAsync(cancellationToken);
    }
}

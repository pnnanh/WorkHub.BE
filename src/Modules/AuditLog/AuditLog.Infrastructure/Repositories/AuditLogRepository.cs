using AuditLog.Domain.Aggregates;
using AuditLog.Domain.Repositories;
using AuditLog.Infrastructure.EF;
using Microsoft.EntityFrameworkCore;
using SharedKernel.Domain.Enums;

namespace AuditLog.Infrastructure.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly AuditLogDbContext _context;

    public AuditLogRepository(AuditLogDbContext context)
    {
        _context = context;
    }

    public async System.Threading.Tasks.Task<AuditLogEntry?> GetByIdAsync(
        AuditLogId id,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<AuditLogEntry>> GetByEntityAsync(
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
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<AuditLogEntry>> GetByUserAsync(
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
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task<List<AuditLogEntry>> SearchAsync(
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

        if (!string.IsNullOrEmpty(entityType))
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
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task AddAsync(
        AuditLogEntry auditLog,
        CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
    }

    public async System.Threading.Tasks.Task<int> CountAsync(
        string? entityType = null,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(a => a.EntityType == entityType);

        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        return await query.CountAsync(cancellationToken);
    }
}

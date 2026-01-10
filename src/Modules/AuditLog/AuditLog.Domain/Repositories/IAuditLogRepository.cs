using AuditLog.Domain.Aggregates;
using SharedKernel.Domain.Enums;

namespace AuditLog.Domain.Repositories;

public interface IAuditLogRepository
{
    System.Threading.Tasks.Task<AuditLogEntry?> GetByIdAsync(AuditLogId id, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<AuditLogEntry>> GetByEntityAsync(string entityType, Guid entityId, int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<AuditLogEntry>> GetByUserAsync(Guid userId, DateTime? startDate, DateTime? endDate, int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<List<AuditLogEntry>> SearchAsync(Guid? userId, string? entityType, Guid? entityId, AuditAction? action, DateTime? startDate, DateTime? endDate, int pageSize, int pageNumber, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task AddAsync(AuditLogEntry auditLog, CancellationToken cancellationToken = default);
    System.Threading.Tasks.Task<int> CountAsync(string? entityType = null, Guid? userId = null, CancellationToken cancellationToken = default);
}

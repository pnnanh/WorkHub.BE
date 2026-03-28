using AuditLog.Application.DTOs;
using SharedKernel.Domain.Enums;

namespace AuditLog.Application.ReadStores;

public interface IAuditLogReadStore
{
    Task<List<AuditLogDto>> SearchAsync(
        Guid? userId,
        string? entityType,
        Guid? entityId,
        AuditAction? action,
        DateTime? startDate,
        DateTime? endDate,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default);

    Task<List<AuditLogDto>> GetByEntityAsync(
        string entityType,
        Guid entityId,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default);

    Task<List<AuditLogDto>> GetByUserAsync(
        Guid userId,
        DateTime? startDate,
        DateTime? endDate,
        int pageSize,
        int pageNumber,
        CancellationToken cancellationToken = default);
}

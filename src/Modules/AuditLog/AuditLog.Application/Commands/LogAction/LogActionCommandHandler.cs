using AuditLog.Domain.Aggregates;
using AuditLog.Domain.Repositories;
using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;

namespace AuditLog.Application.Commands.LogAction;

internal sealed class LogActionCommandHandler : ICommandHandler<LogActionCommand, Result<Guid>>
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAuditLogUnitOfWork _unitOfWork;

    public LogActionCommandHandler(
        IAuditLogRepository auditLogRepository,
        IAuditLogUnitOfWork unitOfWork)
    {
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(LogActionCommand request, CancellationToken cancellationToken)
    {
        var auditLogResult = AuditLogEntry.Create(
            request.UserId,
            request.UserEmail,
            request.Action,
            request.EntityType,
            request.EntityId,
            DateTimeOffset.UtcNow.UtcDateTime,
            request.OldValues,
            request.NewValues,
            request.IpAddress,
            request.UserAgent,
            request.AdditionalData);

        if (auditLogResult.IsFailure)
            return Result<Guid>.Failure(auditLogResult.Error);

        await _auditLogRepository.AddAsync(auditLogResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(auditLogResult.Value.Id.Value);
    }
}

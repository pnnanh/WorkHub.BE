using AuditLog.Domain.Aggregates;
using AuditLog.Domain.Repositories;
using BuildingBlocks;
using BuildingBlocks.Domain;
using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Microsoft.Extensions.Logging;
using SharedKernel.Domain.Enums;
using System.Reflection;
using System.Text.Json;

namespace AuditLog.Application.Events;

/// <summary>
/// Generic handler that audits domain events
/// PLAN B - Phase 1: AuditLog is a pure consumer of domain events
/// 
/// Note: This is a simplified version for Phase 1.
/// In production, you would register specific handlers for each event type
/// or use a pipeline behavior to intercept all INotification<T>
/// </summary>
public class GenericDomainEventAuditHandler<TEvent> : IdempotentDomainEventHandler<TEvent>
    where TEvent : IDomainEvent
{
    private readonly IAuditLogRepository _repository;

    public GenericDomainEventAuditHandler(
        IAuditLogRepository repository,
        IIdempotencyStore idempotency,
        ILogger<GenericDomainEventAuditHandler<TEvent>> logger)
        : base(idempotency, logger)
    {
        _repository = repository;
    }

    protected override string GetHandlerKey(TEvent notification) => $"GenericAudit_{typeof(TEvent).Name}";

    protected override async Task<string> HandleCoreAsync(TEvent notification, CancellationToken cancellationToken)
    {
        var eventTypeName = typeof(TEvent).Name;

        var (entityType, entityId, userId, userEmail) = ExtractEventMetadata(notification);

        var eventData = SensitiveFieldRedactor.SerializeWithRedaction(notification);

        var auditLogResult = AuditLogEntry.Create(
            userId: userId,
            userEmail: userEmail,
            action: DetermineAction(eventTypeName),
            entityType: entityType,
            entityId: entityId,
            utcNow: DateTimeOffset.UtcNow.UtcDateTime,
            oldValues: null,
            newValues: eventData,
            ipAddress: null,
            userAgent: null,
            additionalData: $"EventType: {eventTypeName}, EventId: {notification.EventId}, OccurredOn: {notification.OccurredOn}");

        if (auditLogResult.IsFailure)
        {
            Logger.LogCritical(
                "Failed to create audit log entry for {EventType}: {Error}. Audit record will be lost if not retried.",
                eventTypeName,
                auditLogResult.Error);
            throw new InvalidOperationException(
                $"Audit log entry creation failed for {eventTypeName}: {auditLogResult.Error.Message}");
        }

        await _repository.AddAsync(auditLogResult.Value, cancellationToken);

        Logger.LogInformation(
            "Audited {EventType} for {EntityType} {EntityId}",
            eventTypeName,
            entityType,
            entityId);

        return $"AuditLogId: {auditLogResult.Value.Id.Value}";
    }

    /// <summary>
    /// Extract common metadata from domain events using reflection
    /// PLAN B: Generic extraction pattern
    /// </summary>
    private (string EntityType, Guid EntityId, Guid UserId, string UserEmail) ExtractEventMetadata(TEvent notification)
    {
        var type = typeof(TEvent);
        var entityType = "Unknown";
        var entityId = Guid.Empty;
        var userId = Guid.Empty;
        var userEmail = "system@workhub.com";

        // Try to extract entity type from event name (e.g., TaskCreatedDomainEvent ? Task)
        if (type.Name.EndsWith("DomainEvent"))
        {
            var parts = type.Name.Replace("DomainEvent", "").Split(new[] { "Created", "Updated", "Deleted", "Completed", "Cancelled", "Assigned", "Added", "Removed" }, StringSplitOptions.None);
            if (parts.Length > 0)
                entityType = parts[0];
        }

        // Try to extract entity ID (common property names)
        var idProperty = type.GetProperty("TaskId") ?? 
                        type.GetProperty("OrganizationId") ?? 
                        type.GetProperty("TeamId") ??
                        type.GetProperty("UserId") ??
                        type.GetProperty("MeetingId") ??
                        type.GetProperty("EntityId") ??
                        type.GetProperty("Id");

        if (idProperty?.PropertyType == typeof(Guid))
        {
            entityId = (Guid)(idProperty.GetValue(notification) ?? Guid.Empty);
        }

        // Try to extract user ID (common property names)
        var userIdProperty = type.GetProperty("CreatedBy") ?? 
                            type.GetProperty("UpdatedBy") ??
                            type.GetProperty("AssignedBy") ??
                            type.GetProperty("AddedBy") ??
                            type.GetProperty("RemovedBy") ??
                            type.GetProperty("UserId");

        if (userIdProperty?.PropertyType == typeof(Guid))
        {
            userId = (Guid)(userIdProperty.GetValue(notification) ?? Guid.Empty);
        }

        // Try to extract email
        var emailProperty = type.GetProperty("Email") ?? type.GetProperty("UserEmail");
        if (emailProperty?.PropertyType == typeof(string))
        {
            userEmail = emailProperty.GetValue(notification) as string ?? userEmail;
        }

        return (entityType, entityId, userId, userEmail);
    }

    /// <summary>
    /// Determine audit action from event name
    /// </summary>
    private AuditAction DetermineAction(string eventTypeName)
    {
        if (eventTypeName.Contains("Created") || eventTypeName.Contains("Registered"))
            return AuditAction.Create;
        
        if (eventTypeName.Contains("Deleted") || eventTypeName.Contains("Removed") || eventTypeName.Contains("Cancelled"))
            return AuditAction.Delete;
        
        if (eventTypeName.Contains("Updated") || eventTypeName.Contains("Modified") || 
            eventTypeName.Contains("Completed") || eventTypeName.Contains("Assigned") ||
            eventTypeName.Contains("Added"))
            return AuditAction.Update;
        
        if (eventTypeName.Contains("Archive"))
            return AuditAction.Archive;
        
        if (eventTypeName.Contains("Restore"))
            return AuditAction.Restore;

        return AuditAction.StatusChange; // Default fallback
    }
}



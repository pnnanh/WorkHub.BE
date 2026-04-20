namespace BuildingBlocks.Outbox;

/// <summary>
/// Marker interface for domain events that must be processed with
/// <see cref="OutboxPriority.Critical"/> priority (security, auth revocation, billing).
/// Implement this interface on a domain event to make the OutboxInterceptor assign
/// Critical priority automatically.
/// </summary>
public interface ICriticalDomainEvent { }

/// <summary>
/// Marker interface for domain events that must be processed with
/// <see cref="OutboxPriority.High"/> priority (notifications, reminders).
/// </summary>
public interface IHighPriorityDomainEvent { }

namespace WorkHub.OutboxWorker.Services;

/// <summary>
/// Configurable data retention periods for GDPR compliance.
/// Bound from appsettings "DataRetention" section.
/// </summary>
public sealed class DataRetentionOptions
{
    public const string SectionName = "DataRetention";

    public int NotificationRetentionDays { get; set; } = 30;
    public int FileRetentionDays { get; set; } = 7;
    public int OutboxRetentionDays { get; set; } = 7;
    public int TokenRetentionDays { get; set; } = 7;
    public int AuditLogRetentionDays { get; set; } = 90;
    public int IdempotencyRetentionDays { get; set; } = 30;
}

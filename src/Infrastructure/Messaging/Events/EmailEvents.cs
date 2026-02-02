using BuildingBlocks.Messaging;

namespace Infrastructure.Messaging.Events;

/// <summary>
/// Integration event for sending emails via message queue
/// </summary>
public sealed record SendEmailEvent : IntegrationEvent
{
    /// <summary>
    /// Recipient email address
    /// </summary>
    public required string To { get; init; }

    /// <summary>
    /// Email subject
    /// </summary>
    public required string Subject { get; init; }

    /// <summary>
    /// Email body (HTML or plain text)
    /// </summary>
    public required string Body { get; init; }

    /// <summary>
    /// Whether the body is HTML
    /// </summary>
    public bool IsHtml { get; init; } = true;

    /// <summary>
    /// CC recipients
    /// </summary>
    public List<string>? Cc { get; init; }

    /// <summary>
    /// BCC recipients
    /// </summary>
    public List<string>? Bcc { get; init; }

    /// <summary>
    /// Reply-to address
    /// </summary>
    public string? ReplyTo { get; init; }

    /// <summary>
    /// Email priority
    /// </summary>
    public EmailPriority Priority { get; init; } = EmailPriority.Normal;

    /// <summary>
    /// Attachment file paths (if any)
    /// </summary>
    public List<string>? AttachmentPaths { get; init; }

    /// <summary>
    /// Custom headers
    /// </summary>
    public Dictionary<string, string>? Headers { get; init; }
}

/// <summary>
/// Integration event for sending templated emails
/// </summary>
public sealed record SendTemplatedEmailEvent : IntegrationEvent
{
    /// <summary>
    /// Recipient email address
    /// </summary>
    public required string To { get; init; }

    /// <summary>
    /// Template name/identifier
    /// </summary>
    public required string TemplateName { get; init; }

    /// <summary>
    /// Template data for placeholder replacement
    /// </summary>
    public Dictionary<string, object> TemplateData { get; init; } = new();

    /// <summary>
    /// CC recipients
    /// </summary>
    public List<string>? Cc { get; init; }

    /// <summary>
    /// Email priority
    /// </summary>
    public EmailPriority Priority { get; init; } = EmailPriority.Normal;
}

/// <summary>
/// Integration event for sending bulk emails
/// </summary>
public sealed record SendBulkEmailEvent : IntegrationEvent
{
    /// <summary>
    /// List of recipient email addresses
    /// </summary>
    public required List<string> Recipients { get; init; }

    /// <summary>
    /// Template name/identifier
    /// </summary>
    public required string TemplateName { get; init; }

    /// <summary>
    /// Common template data for all recipients
    /// </summary>
    public Dictionary<string, object> CommonTemplateData { get; init; } = new();

    /// <summary>
    /// Per-recipient specific data (keyed by email address)
    /// </summary>
    public Dictionary<string, Dictionary<string, object>>? RecipientSpecificData { get; init; }
}

/// <summary>
/// Email priority levels
/// </summary>
public enum EmailPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}

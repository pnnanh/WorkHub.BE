namespace Infrastructure.Email;

/// <summary>
/// Represents an email message to be sent
/// </summary>
public sealed class EmailMessage
{
    public required string To { get; init; }
    public string? ToName { get; init; }
    public required string Subject { get; init; }
    public required string Body { get; init; }
    public bool IsHtml { get; init; } = true;
    public List<string>? Cc { get; init; }
    public List<string>? Bcc { get; init; }
    public List<EmailAttachment>? Attachments { get; init; }
    public Dictionary<string, string>? Headers { get; init; }
}

/// <summary>
/// Represents an email attachment
/// </summary>
public sealed class EmailAttachment
{
    public required string FileName { get; init; }
    public required byte[] Content { get; init; }
    public required string ContentType { get; init; }
}

/// <summary>
/// Result of sending an email
/// </summary>
public sealed class EmailResult
{
    public bool Success { get; init; }
    public string? MessageId { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime SentAt { get; init; }

    public static EmailResult SuccessResult(string messageId) => new()
    {
        Success = true,
        MessageId = messageId,
        SentAt = DateTime.UtcNow
    };

    public static EmailResult FailureResult(string error) => new()
    {
        Success = false,
        ErrorMessage = error,
        SentAt = DateTime.UtcNow
    };
}

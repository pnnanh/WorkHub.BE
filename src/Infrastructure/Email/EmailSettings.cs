namespace Infrastructure.Email;

/// <summary>
/// Email configuration settings
/// Supports both SMTP and SendGrid providers
/// </summary>
public sealed class EmailSettings
{
    public const string SectionName = "Email";

    // Common settings
    public string FromEmail { get; init; } = string.Empty;
    public string FromName { get; init; } = "WorkHub";
    
    // Provider selection
    public EmailProvider Provider { get; init; } = EmailProvider.Smtp;

    // SMTP settings
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public string SmtpUsername { get; init; } = string.Empty;
    public string SmtpPassword { get; init; } = string.Empty;
    public bool EnableSsl { get; init; } = true;
    public bool SmtpEnableSsl { get; init; } = true; // Alias for EnableSsl
}

/// <summary>
/// Enhanced email options with template support
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    // Common settings
    public string FromEmail { get; init; } = string.Empty;
    public string FromName { get; init; } = "WorkHub";
    
    // Provider selection
    public EmailProvider Provider { get; init; } = EmailProvider.Smtp;

    // SMTP settings
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public string SmtpUsername { get; init; } = string.Empty;
    public string SmtpPassword { get; init; } = string.Empty;
    public bool SmtpEnableSsl { get; init; } = true;

    // SendGrid settings
    public string? SendGridApiKey { get; init; }

    // Template ID mappings (optional)
    // Maps template identifiers to provider-specific template IDs
    public Dictionary<string, string>? TemplateMapping { get; init; }
}

/// <summary>
/// Email service provider
/// </summary>
public enum EmailProvider
{
    Smtp = 0,
    SendGrid = 1,
    Mailgun = 2  // Future support
}


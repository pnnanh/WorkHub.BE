namespace Infrastructure.Email;

/// <summary>
/// Email configuration settings
/// </summary>
public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; } = 587;
    public string SmtpUsername { get; init; } = string.Empty;
    public string SmtpPassword { get; init; } = string.Empty;
    public string FromEmail { get; init; } = string.Empty;
    public string FromName { get; init; } = "WorkHub";
    public bool EnableSsl { get; init; } = true;
    public bool SmtpEnableSsl { get; init; } = true; // Alias for EnableSsl
}

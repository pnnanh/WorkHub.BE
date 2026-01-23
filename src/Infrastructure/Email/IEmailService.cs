namespace Infrastructure.Email;

/// <summary>
/// Interface for email service
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Send a simple email
    /// </summary>
    Task<EmailResult> SendEmailAsync(
        string to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Send an email to multiple recipients
    /// </summary>
    Task<List<EmailResult>> SendEmailAsync(
        string[] to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Send an email using a template
    /// </summary>
    Task<EmailResult> SendTemplateEmailAsync<T>(
        string to,
        string templateName,
        T model,
        CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Send a complex email message
    /// </summary>
    Task<EmailResult> SendEmailAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Interface for email template rendering
/// </summary>
public interface IEmailTemplateService
{
    /// <summary>
    /// Render a template with the provided model
    /// </summary>
    Task<string> RenderTemplateAsync<TModel>(
        string templateName,
        TModel model,
        CancellationToken cancellationToken = default) where TModel : class;

    /// <summary>
    /// Check if a template exists
    /// </summary>
    bool TemplateExists(string templateName);
}

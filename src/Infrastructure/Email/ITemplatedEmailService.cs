namespace Infrastructure.Email;

/// <summary>
/// Enhanced email service interface supporting templates and metadata
/// </summary>
public interface ITemplatedEmailService
{
    /// <summary>
    /// Send email using a template
    /// </summary>
    Task<EmailResult> SendTemplateEmailAsync<TModel>(
        string to,
        string templateId,
        TModel templateData,
        CancellationToken cancellationToken = default) where TModel : class;

    /// <summary>
    /// Send email to multiple recipients using a template
    /// </summary>
    Task<EmailResult> SendBulkTemplateEmailAsync<TModel>(
        IEnumerable<string> recipients,
        string templateId,
        TModel templateData,
        CancellationToken cancellationToken = default) where TModel : class;

    /// <summary>
    /// Send email with personalized data for each recipient
    /// </summary>
    Task<EmailResult> SendPersonalizedTemplateEmailAsync<TModel>(
        Dictionary<string, TModel> recipientData,
        string templateId,
        CancellationToken cancellationToken = default) where TModel : class;
}


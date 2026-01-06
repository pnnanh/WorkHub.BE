namespace Infrastructure.Email;

/// <summary>
/// Interface for email service
/// </summary>
public interface IEmailService
{
    Task SendEmailAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default);

    Task SendEmailAsync(
        string[] to,
        string subject,
        string body,
        CancellationToken cancellationToken = default);

    Task SendTemplateEmailAsync<T>(
        string to,
        string templateName,
        T model,
        CancellationToken cancellationToken = default) where T : class;
}

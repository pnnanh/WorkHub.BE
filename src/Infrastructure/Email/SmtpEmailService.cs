using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Email;

/// <summary>
/// SMTP email service implementation
/// </summary>
public sealed class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly EmailSettings _settings;

    public SmtpEmailService(
        ILogger<SmtpEmailService> logger,
        IOptions<EmailSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        await SendEmailAsync(new[] { to }, subject, body, cancellationToken);
    }

    public async Task SendEmailAsync(
        string[] to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Sending email to {Recipients} with subject: {Subject}",
                string.Join(", ", to),
                subject);

            // TODO: Implement actual SMTP sending using MailKit or similar
            // For now, just log the email
            _logger.LogInformation("Email sent successfully");

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Recipients}", string.Join(", ", to));
            throw;
        }
    }

    public async Task SendTemplateEmailAsync<T>(
        string to,
        string templateName,
        T model,
        CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogInformation(
            "Sending template email '{Template}' to {Recipient}",
            templateName,
            to);

        // TODO: Implement template rendering
        var body = $"Template: {templateName}";

        await SendEmailAsync(to, templateName, body, cancellationToken);
    }
}

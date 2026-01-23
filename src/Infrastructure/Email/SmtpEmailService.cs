using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace Infrastructure.Email;

/// <summary>
/// SMTP email service implementation
/// </summary>
public sealed class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly EmailSettings _settings;
    private readonly IEmailTemplateService _templateService;

    public SmtpEmailService(
        ILogger<SmtpEmailService> logger,
        IOptions<EmailSettings> settings,
        IEmailTemplateService templateService)
    {
        _logger = logger;
        _settings = settings.Value;
        _templateService = templateService;
    }

    public async Task<EmailResult> SendEmailAsync(
        string to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default)
    {
        var message = new EmailMessage
        {
            To = to,
            Subject = subject,
            Body = body,
            IsHtml = isHtml
        };

        return await SendEmailAsync(message, cancellationToken);
    }

    public async Task<List<EmailResult>> SendEmailAsync(
        string[] to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default)
    {
        var results = new List<EmailResult>();

        foreach (var recipient in to)
        {
            var result = await SendEmailAsync(recipient, subject, body, isHtml, cancellationToken);
            results.Add(result);
        }

        return results;
    }

    public async Task<EmailResult> SendTemplateEmailAsync<T>(
        string to,
        string templateName,
        T model,
        CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var body = await _templateService.RenderTemplateAsync(templateName, model, cancellationToken);
            var subject = GetSubjectForTemplate(templateName);

            return await SendEmailAsync(to, subject, body, true, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send template email {TemplateName} to {To}", templateName, to);
            return EmailResult.FailureResult($"Template rendering failed: {ex.Message}");
        }
    }

    public async Task<EmailResult> SendEmailAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Sending email to {To} with subject: {Subject}", message.To, message.Subject);

            // Check if SMTP is configured
            if (string.IsNullOrEmpty(_settings.SmtpHost))
            {
                _logger.LogWarning("SMTP not configured. Email logged but not sent.");
                _logger.LogInformation("Email Content: To={To}, Subject={Subject}, Body={Body}",
                    message.To, message.Subject, message.Body);
                return EmailResult.SuccessResult("logged-only");
            }

            using var client = CreateSmtpClient();
            using var mailMessage = CreateMailMessage(message);

            await client.SendMailAsync(mailMessage, cancellationToken);

            _logger.LogInformation("Email sent successfully to {To}", message.To);
            return EmailResult.SuccessResult(Guid.NewGuid().ToString());
        }
        catch (SmtpException ex)
        {
            _logger.LogError(ex, "SMTP error sending email to {To}: {StatusCode}", message.To, ex.StatusCode);
            return EmailResult.FailureResult($"SMTP error: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", message.To);
            return EmailResult.FailureResult($"Failed to send email: {ex.Message}");
        }
    }

    private SmtpClient CreateSmtpClient()
    {
        var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            Credentials = new NetworkCredential(_settings.SmtpUsername, _settings.SmtpPassword),
            EnableSsl = _settings.SmtpEnableSsl,
            Timeout = 30000 // 30 seconds
        };

        return client;
    }

    private MailMessage CreateMailMessage(EmailMessage message)
    {
        var mailMessage = new MailMessage
        {
            From = new MailAddress(_settings.FromEmail, _settings.FromName),
            Subject = message.Subject,
            Body = message.Body,
            IsBodyHtml = message.IsHtml
        };

        mailMessage.To.Add(new MailAddress(message.To, message.ToName ?? message.To));

        if (message.Cc != null)
        {
            foreach (var cc in message.Cc)
            {
                mailMessage.CC.Add(cc);
            }
        }

        if (message.Bcc != null)
        {
            foreach (var bcc in message.Bcc)
            {
                mailMessage.Bcc.Add(bcc);
            }
        }

        if (message.Attachments != null)
        {
            foreach (var attachment in message.Attachments)
            {
                var stream = new MemoryStream(attachment.Content);
                mailMessage.Attachments.Add(new Attachment(stream, attachment.FileName, attachment.ContentType));
            }
        }

        if (message.Headers != null)
        {
            foreach (var header in message.Headers)
            {
                mailMessage.Headers.Add(header.Key, header.Value);
            }
        }

        return mailMessage;
    }

    private static string GetSubjectForTemplate(string templateName)
    {
        return templateName switch
        {
            "WelcomeEmail" => "Welcome to WorkHub!",
            "TaskReminder" => "?? Task Reminder",
            "MeetingReminder" => "?? Meeting Reminder",
            "TeamInvitation" => "?? Team Invitation",
            "PasswordReset" => "?? Reset Your Password",
            "OrganizationInvitation" => "?? Organization Invitation",
            _ => "Notification from WorkHub"
        };
    }
}

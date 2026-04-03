using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BuildingBlocks.Results;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Infrastructure.Email;

/// <summary>
/// SendGrid implementation of templated email service
/// </summary>
public sealed class SendGridEmailService : ITemplatedEmailService
{
    private readonly SendGridClient _client;
    private readonly EmailOptions _options;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(
        IOptions<EmailOptions> options,
        ILogger<SendGridEmailService> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (string.IsNullOrEmpty(_options.SendGridApiKey))
        {
            throw new InvalidOperationException(ErrorCodes.EmailSendGridApiKeyMissing);
        }

        _client = new SendGridClient(_options.SendGridApiKey);
    }

    public async Task<EmailResult> SendTemplateEmailAsync<TModel>(
        string to,
        string templateId,
        TModel templateData,
        CancellationToken cancellationToken = default) where TModel : class
    {
        try
        {
            var msg = new SendGridMessage
            {
                From = new EmailAddress(_options.FromEmail, _options.FromName),
                TemplateId = GetTemplateId(templateId)
            };

            msg.AddTo(new EmailAddress(to));
            msg.SetTemplateData(templateData);

            var response = await _client.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault();
                
                _logger.LogInformation(
                    "Email sent successfully to {To} using template {TemplateId}. MessageId: {MessageId}",
                    to, templateId, messageId);

                return EmailResult.SuccessResult(messageId ?? "unknown");
            }

            var body = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Failed to send email to {To}. Status: {StatusCode}, Body: {Body}",
                to, response.StatusCode, body);

            return EmailResult.FailureResult($"SendGrid returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending email to {To} using template {TemplateId}", to, templateId);
            return EmailResult.FailureResult(ex.Message);
        }
    }

    public async Task<EmailResult> SendBulkTemplateEmailAsync<TModel>(
        IEnumerable<string> recipients,
        string templateId,
        TModel templateData,
        CancellationToken cancellationToken = default) where TModel : class
    {
        try
        {
            var msg = new SendGridMessage
            {
                From = new EmailAddress(_options.FromEmail, _options.FromName),
                TemplateId = GetTemplateId(templateId)
            };

            msg.AddTos(recipients.Select(r => new EmailAddress(r)).ToList());
            msg.SetTemplateData(templateData);

            var response = await _client.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault();
                
                _logger.LogInformation(
                    "Bulk email sent to {Count} recipients using template {TemplateId}",
                    recipients.Count(), templateId);

                return EmailResult.SuccessResult(messageId ?? "unknown");
            }

            var body = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Failed to send bulk email. Status: {StatusCode}, Body: {Body}",
                response.StatusCode, body);

            return EmailResult.FailureResult($"SendGrid returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending bulk email using template {TemplateId}", templateId);
            return EmailResult.FailureResult(ex.Message);
        }
    }

    public async Task<EmailResult> SendPersonalizedTemplateEmailAsync<TModel>(
        Dictionary<string, TModel> recipientData,
        string templateId,
        CancellationToken cancellationToken = default) where TModel : class
    {
        try
        {
            var msg = new SendGridMessage
            {
                From = new EmailAddress(_options.FromEmail, _options.FromName),
                TemplateId = GetTemplateId(templateId)
            };

            // Add recipients with personalized data
            var personalizations = recipientData.Select(kvp => new Personalization
            {
                Tos = new List<EmailAddress> { new EmailAddress(kvp.Key) },
                TemplateData = kvp.Value
            }).ToList();

            msg.Personalizations = personalizations;

            var response = await _client.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var messageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault();
                
                _logger.LogInformation(
                    "Personalized email sent to {Count} recipients using template {TemplateId}",
                    recipientData.Count, templateId);

                return EmailResult.SuccessResult(messageId ?? "unknown");
            }

            var body = await response.Body.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Failed to send personalized email. Status: {StatusCode}, Body: {Body}",
                response.StatusCode, body);

            return EmailResult.FailureResult($"SendGrid returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception sending personalized email using template {TemplateId}", templateId);
            return EmailResult.FailureResult(ex.Message);
        }
    }

    /// <summary>
    /// Maps template identifiers to SendGrid template IDs
    /// Template IDs are configured in SendGrid dashboard
    /// </summary>
    private string GetTemplateId(string templateIdentifier)
    {
        // Check if template ID mapping is configured
        if (_options.TemplateMapping != null &&
            _options.TemplateMapping.TryGetValue(templateIdentifier, out var mappedId))
        {
            return mappedId;
        }

        // Fallback to template identifier as-is
        _logger.LogWarning(
            "No template mapping found for {TemplateId}, using identifier as-is",
            templateIdentifier);

        return templateIdentifier;
    }
}

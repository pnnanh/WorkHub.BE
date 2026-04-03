using BuildingBlocks.Messaging;
using BuildingBlocks.Results;
using Infrastructure.Email;
using Infrastructure.Messaging.Events;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Messaging.Consumers;

/// <summary>
/// Consumer for processing email events from RabbitMQ
/// </summary>
public sealed class SendEmailConsumer : IMessageConsumer<SendEmailEvent>
{
    private readonly IEmailService _emailService;
    private readonly ILogger<SendEmailConsumer> _logger;

    public SendEmailConsumer(
        IEmailService emailService,
        ILogger<SendEmailConsumer> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public async Task HandleAsync(SendEmailEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing email to {Recipient}: {Subject}",
            message.To, message.Subject);

        try
        {
            var emailMessage = new EmailMessage
            {
                To = message.To,
                Subject = message.Subject,
                Body = message.Body,
                IsHtml = message.IsHtml,
                Cc = message.Cc ?? new List<string>(),
                Bcc = message.Bcc ?? new List<string>()
            };

            var result = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            if (result.Success)
            {
                _logger.LogDebug(
                    "Successfully sent email {EventId} to {Recipient}",
                    message.EventId, message.To);
            }
            else
            {
                _logger.LogWarning(
                    "Failed to send email {EventId} to {Recipient}: {Error}",
                    message.EventId, message.To, result.ErrorMessage);
                throw new InvalidOperationException(ErrorCodes.GeneralServiceUnavailable);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send email {EventId} to {Recipient}",
                message.EventId, message.To);
            throw new InvalidOperationException(
                ErrorCodes.GeneralServiceUnavailable,
                ex);
        }
    }
}

/// <summary>
/// Consumer for processing templated email events from RabbitMQ
/// </summary>
public sealed class SendTemplatedEmailConsumer : IMessageConsumer<SendTemplatedEmailEvent>
{
    private readonly IEmailService _emailService;
    private readonly IEmailTemplateService _templateService;
    private readonly ILogger<SendTemplatedEmailConsumer> _logger;

    public SendTemplatedEmailConsumer(
        IEmailService emailService,
        IEmailTemplateService templateService,
        ILogger<SendTemplatedEmailConsumer> logger)
    {
        _emailService = emailService;
        _templateService = templateService;
        _logger = logger;
    }

    public async Task HandleAsync(SendTemplatedEmailEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing templated email to {Recipient} using template {TemplateName}",
            message.To, message.TemplateName);

        try
        {
            // Render template body
            var body = await _templateService.RenderTemplateAsync(
                message.TemplateName,
                message.TemplateData,
                cancellationToken);

            // Get subject from template data or use a default
            var subject = message.TemplateData.TryGetValue("Subject", out var subjectObj) 
                ? subjectObj?.ToString() ?? message.TemplateName 
                : message.TemplateName;

            var emailMessage = new EmailMessage
            {
                To = message.To,
                Subject = subject,
                Body = body,
                IsHtml = true,
                Cc = message.Cc ?? new List<string>()
            };

            var result = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            if (result.Success)
            {
                _logger.LogDebug(
                    "Successfully sent templated email {EventId} to {Recipient}",
                    message.EventId, message.To);
            }
            else
            {
                _logger.LogWarning(
                    "Failed to send templated email {EventId} to {Recipient}: {Error}",
                    message.EventId, message.To, result.ErrorMessage);
                throw new InvalidOperationException(ErrorCodes.GeneralServiceUnavailable);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send templated email {EventId} to {Recipient}",
                message.EventId, message.To);
            throw new InvalidOperationException(
                ErrorCodes.GeneralServiceUnavailable,
                ex);
        }
    }
}

/// <summary>
/// Consumer for processing bulk email events from RabbitMQ
/// </summary>
public sealed class SendBulkEmailConsumer : IMessageConsumer<SendBulkEmailEvent>
{
    private readonly IEmailService _emailService;
    private readonly IEmailTemplateService _templateService;
    private readonly ILogger<SendBulkEmailConsumer> _logger;

    public SendBulkEmailConsumer(
        IEmailService emailService,
        IEmailTemplateService templateService,
        ILogger<SendBulkEmailConsumer> logger)
    {
        _emailService = emailService;
        _templateService = templateService;
        _logger = logger;
    }

    public async Task HandleAsync(SendBulkEmailEvent message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Processing bulk email to {RecipientCount} recipients using template {TemplateName}",
            message.Recipients.Count, message.TemplateName);

        var successCount = 0;
        var failureCount = 0;

        foreach (var recipient in message.Recipients)
        {
            try
            {
                // Merge common and recipient-specific data
                var templateData = new Dictionary<string, object>(message.CommonTemplateData);

                if (message.RecipientSpecificData?.TryGetValue(recipient, out var specificData) == true)
                {
                    foreach (var kvp in specificData)
                    {
                        templateData[kvp.Key] = kvp.Value;
                    }
                }

                var body = await _templateService.RenderTemplateAsync(
                    message.TemplateName,
                    templateData,
                    cancellationToken);

                var subject = templateData.TryGetValue("Subject", out var subjectObj)
                    ? subjectObj?.ToString() ?? message.TemplateName
                    : message.TemplateName;

                var emailMessage = new EmailMessage
                {
                    To = recipient,
                    Subject = subject,
                    Body = body,
                    IsHtml = true
                };

                var result = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

                if (result.Success)
                {
                    successCount++;
                }
                else
                {
                    failureCount++;
                    _logger.LogWarning(
                        "Failed to send email to {Recipient}: {Error}",
                        recipient, result.ErrorMessage);
                }

                // Small delay between emails to avoid rate limiting
                await Task.Delay(100, cancellationToken);
            }
            catch (Exception ex)
            {
                failureCount++;
                _logger.LogWarning(
                    ex,
                    "Failed to send email to {Recipient} in bulk batch {EventId}",
                    recipient, message.EventId);
            }
        }

        _logger.LogInformation(
            "Bulk email {EventId} completed: {SuccessCount} sent, {FailureCount} failed",
            message.EventId, successCount, failureCount);

        if (failureCount > 0 && successCount == 0)
        {
            throw new InvalidOperationException(
                ErrorCodes.GeneralServiceUnavailable);
        }
    }
}

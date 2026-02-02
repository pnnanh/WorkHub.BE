using BuildingBlocks.Domain;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Email.Templates;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Users.Domain.Events;

namespace Infrastructure.EventHandlers;

/// <summary>
/// Handles password reset completed event by sending confirmation email
/// </summary>
public sealed class PasswordResetCompletedDomainEventHandler 
    : IDomainEventHandler<PasswordResetCompletedDomainEvent>
{
    private readonly IEmailService _emailService;
    private readonly ILogger<PasswordResetCompletedDomainEventHandler> _logger;
    private readonly ApplicationSettings _appSettings;

    public PasswordResetCompletedDomainEventHandler(
        IEmailService emailService,
        ILogger<PasswordResetCompletedDomainEventHandler> logger,
        IOptions<ApplicationSettings> appSettings)
    {
        _emailService = emailService;
        _logger = logger;
        _appSettings = appSettings.Value;
    }

    public async Task Handle(PasswordResetCompletedDomainEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Processing password reset completed event for user {UserId} ({Email})",
                notification.UserId,
                notification.Email);

            // Create email template
            var emailTemplate = new PasswordResetSuccessEmailTemplate
            {
                UserName = notification.Email.Split('@')[0], // Use email prefix as name for now
                Email = notification.Email,
                ResetAt = notification.ResetAt,
                LoginUrl = _appSettings.GetLoginUrl()
            };

            // Send confirmation email
            var emailMessage = new EmailMessage
            {
                To = notification.Email,
                Subject = emailTemplate.Subject,
                Body = emailTemplate.HtmlBody,
                IsHtml = true
            };

            await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            _logger.LogInformation(
                "Password reset confirmation email sent successfully to {Email}",
                notification.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send password reset confirmation email to {Email} for user {UserId}",
                notification.Email,
                notification.UserId);

            // Don't throw - this is a notification email, not critical
        }
    }
}


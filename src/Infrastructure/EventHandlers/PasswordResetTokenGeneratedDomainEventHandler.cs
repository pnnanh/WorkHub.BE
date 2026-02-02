using BuildingBlocks.Domain;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Email.Templates;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Users.Domain.Events;

namespace Infrastructure.EventHandlers;

/// <summary>
/// Handles password reset token generated event by sending email to user
/// </summary>
public sealed class PasswordResetTokenGeneratedDomainEventHandler 
    : IDomainEventHandler<PasswordResetTokenGeneratedDomainEvent>
{
    private readonly IEmailService _emailService;
    private readonly ILogger<PasswordResetTokenGeneratedDomainEventHandler> _logger;
    private readonly ApplicationSettings _appSettings;

    public PasswordResetTokenGeneratedDomainEventHandler(
        IEmailService emailService,
        ILogger<PasswordResetTokenGeneratedDomainEventHandler> logger,
        IOptions<ApplicationSettings> appSettings)
    {
        _emailService = emailService;
        _logger = logger;
        _appSettings = appSettings.Value;
    }

    public async Task Handle(PasswordResetTokenGeneratedDomainEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Processing password reset token generated event for user {UserId} ({Email})",
                notification.UserId,
                notification.Email);

            // Generate reset URL using configuration
            var resetUrl = _appSettings.GetResetPasswordUrl(notification.ResetToken);

            // Create email template
            var emailTemplate = new PasswordResetEmailTemplate
            {
                UserName = notification.Email.Split('@')[0], // Use email prefix as name for now
                Email = notification.Email,
                ResetUrl = resetUrl,
                ResetToken = notification.ResetToken,
                ExpiresAt = notification.ExpiresAt
            };

            // Send email
            var emailMessage = new EmailMessage
            {
                To = notification.Email,
                Subject = emailTemplate.Subject,
                Body = emailTemplate.HtmlBody,
                IsHtml = true
            };

            await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            _logger.LogInformation(
                "Password reset email sent successfully to {Email}",
                notification.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send password reset email to {Email} for user {UserId}",
                notification.Email,
                notification.UserId);

            // Don't throw - this is a non-critical failure
            // User can still use the token even if email fails
        }
    }
}


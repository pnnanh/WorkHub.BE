using BuildingBlocks.Domain;
using Infrastructure.Configuration;
using Infrastructure.Email;
using Infrastructure.Email.Templates;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Users.Domain.Events;

namespace Infrastructure.EventHandlers;

/// <summary>
/// Handles UserRegisteredDomainEvent and sends email verification link to the new user
/// </summary>
public sealed class UserRegisteredEmailVerificationHandler
    : IDomainEventHandler<UserRegisteredDomainEvent>
{
    private readonly IEmailService _emailService;
    private readonly ILogger<UserRegisteredEmailVerificationHandler> _logger;
    private readonly ApplicationSettings _appSettings;

    public UserRegisteredEmailVerificationHandler(
        IEmailService emailService,
        ILogger<UserRegisteredEmailVerificationHandler> logger,
        IOptions<ApplicationSettings> appSettings)
    {
        _emailService = emailService;
        _logger = logger;
        _appSettings = appSettings.Value;
    }

    public async Task Handle(UserRegisteredDomainEvent notification, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Sending email verification for new user {UserId} ({Email})",
                notification.UserId,
                notification.Email);

            var verificationUrl = _appSettings.GetVerifyEmailUrl(notification.UserId, notification.VerificationToken);

            var emailTemplate = new EmailVerificationEmailTemplate
            {
                UserName = $"{notification.FirstName} {notification.LastName}".Trim(),
                Email = notification.Email,
                UserId = notification.UserId.ToString(),
                VerificationUrl = verificationUrl,
                VerificationToken = notification.VerificationToken
            };

            var emailMessage = new EmailMessage
            {
                To = notification.Email,
                Subject = emailTemplate.Subject,
                Body = emailTemplate.HtmlBody,
                IsHtml = true
            };

            await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            _logger.LogInformation(
                "Verification email sent successfully to {Email}",
                notification.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send verification email to {Email} for user {UserId}",
                notification.Email,
                notification.UserId);

            // Do not rethrow — email failure should not block the registration flow
        }
    }
}

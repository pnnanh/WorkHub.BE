namespace Infrastructure.Email.Templates;

/// <summary>
/// Email template for successful password reset confirmation
/// </summary>
public sealed class PasswordResetSuccessEmailTemplate
{
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime ResetAt { get; init; }
    public string LoginUrl { get; init; } = "https://workhub.com/auth/login";

    public string Subject => "Your WorkHub Password Has Been Reset";

    public string HtmlBody => $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>{Subject}</title>
    <style>
        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
            line-height: 1.6;
            color: #333;
            max-width: 600px;
            margin: 0 auto;
            padding: 20px;
        }}
        .container {{
            background-color: #ffffff;
            border-radius: 8px;
            padding: 40px;
            box-shadow: 0 2px 4px rgba(0,0,0,0.1);
        }}
        .header {{
            text-align: center;
            margin-bottom: 30px;
        }}
        .logo {{
            font-size: 32px;
            font-weight: bold;
            color: #10B981;
            margin-bottom: 10px;
        }}
        .title {{
            font-size: 24px;
            font-weight: 600;
            color: #1F2937;
            margin-bottom: 20px;
        }}
        .success-icon {{
            font-size: 48px;
            color: #10B981;
            margin-bottom: 20px;
        }}
        .content {{
            color: #4B5563;
            margin-bottom: 30px;
        }}
        .button {{
            display: inline-block;
            background-color: #10B981;
            color: #ffffff;
            text-decoration: none;
            padding: 14px 32px;
            border-radius: 6px;
            font-weight: 600;
            text-align: center;
            margin: 20px 0;
        }}
        .button:hover {{
            background-color: #059669;
        }}
        .info-box {{
            background-color: #EFF6FF;
            border-left: 4px solid #3B82F6;
            padding: 16px;
            margin: 20px 0;
            border-radius: 4px;
        }}
        .warning {{
            background-color: #FEF3C7;
            border-left: 4px solid #F59E0B;
            padding: 16px;
            margin: 20px 0;
            border-radius: 4px;
        }}
        .footer {{
            margin-top: 40px;
            padding-top: 20px;
            border-top: 1px solid #E5E7EB;
            color: #6B7280;
            font-size: 14px;
            text-align: center;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""logo"">? WorkHub</div>
            <div class=""success-icon"">?</div>
            <div class=""title"">Password Successfully Reset</div>
        </div>

        <div class=""content"">
            <p>Hello <strong>{UserName}</strong>,</p>
            
            <p>Your WorkHub password has been successfully reset for the account <strong>{Email}</strong>.</p>

            <div class=""info-box"">
                <strong>Reset Details:</strong>
                <ul style=""margin: 10px 0; padding-left: 20px;"">
                    <li>Date/Time: {ResetAt:MMMM dd, yyyy 'at' h:mm tt} UTC</li>
                    <li>Account: {Email}</li>
                </ul>
            </div>

            <p>You can now log in to your account using your new password:</p>
            
            <div style=""text-align: center;"">
                <a href=""{LoginUrl}"" class=""button"">Log In to WorkHub</a>
            </div>

            <div class=""warning"">
                <strong>?? Didn't reset your password?</strong>
                <p style=""margin: 10px 0;"">
                    If you didn't perform this password reset, your account may be compromised. 
                    Please contact our support team immediately and secure your account.
                </p>
            </div>

            <p><strong>Security Tips:</strong></p>
            <ul>
                <li>Never share your password with anyone</li>
                <li>Use a unique password for WorkHub</li>
                <li>Enable two-factor authentication for extra security</li>
                <li>Regularly update your password</li>
            </ul>
        </div>

        <div class=""footer"">
            <p>This is an automated message from WorkHub. Please do not reply to this email.</p>
            <p>If you have questions, contact our support team.</p>
            <p style=""margin-top: 20px; color: #9CA3AF; font-size: 12px;"">
                © 2025 WorkHub. All rights reserved.
            </p>
        </div>
    </div>
</body>
</html>";

    public string PlainTextBody => $@"
WorkHub - Password Successfully Reset

Hello {UserName},

Your WorkHub password has been successfully reset for the account {Email}.

Reset Details:
- Date/Time: {ResetAt:MMMM dd, yyyy 'at' h:mm tt} UTC
- Account: {Email}

You can now log in to your account using your new password:
{LoginUrl}

SECURITY NOTICE:
If you didn't perform this password reset, your account may be compromised.
Please contact our support team immediately.

Security Tips:
- Never share your password with anyone
- Use a unique password for WorkHub
- Enable two-factor authentication for extra security
- Regularly update your password

This is an automated message from WorkHub.
© 2025 WorkHub. All rights reserved.
";
}

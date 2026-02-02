namespace Infrastructure.Email.Templates;

/// <summary>
/// Email template for password reset requests
/// </summary>
public sealed class PasswordResetEmailTemplate
{
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string ResetUrl { get; init; } = string.Empty;
    public string ResetToken { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public int ExpirationHours => (int)(ExpiresAt - DateTime.UtcNow).TotalHours;

    public string Subject => "Reset Your WorkHub Password";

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
            color: #4F46E5;
            margin-bottom: 10px;
        }}
        .title {{
            font-size: 24px;
            font-weight: 600;
            color: #1F2937;
            margin-bottom: 20px;
        }}
        .content {{
            color: #4B5563;
            margin-bottom: 30px;
        }}
        .button {{
            display: inline-block;
            background-color: #4F46E5;
            color: #ffffff;
            text-decoration: none;
            padding: 14px 32px;
            border-radius: 6px;
            font-weight: 600;
            text-align: center;
            margin: 20px 0;
        }}
        .button:hover {{
            background-color: #4338CA;
        }}
        .token-box {{
            background-color: #F3F4F6;
            border: 1px solid #E5E7EB;
            border-radius: 6px;
            padding: 16px;
            margin: 20px 0;
            font-family: 'Courier New', monospace;
            font-size: 14px;
            word-break: break-all;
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
        .expiration {{
            color: #DC2626;
            font-weight: 600;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""logo"">?? WorkHub</div>
            <div class=""title"">Password Reset Request</div>
        </div>

        <div class=""content"">
            <p>Hello <strong>{UserName}</strong>,</p>
            
            <p>We received a request to reset the password for your WorkHub account associated with <strong>{Email}</strong>.</p>
            
            <p>Click the button below to reset your password:</p>
            
            <div style=""text-align: center;"">
                <a href=""{ResetUrl}"" class=""button"">Reset Password</a>
            </div>

            <p>Or copy and paste this link into your browser:</p>
            <div class=""token-box"">{ResetUrl}</div>

            <div class=""warning"">
                <strong>?? Security Notice:</strong>
                <ul style=""margin: 10px 0; padding-left: 20px;"">
                    <li>This link will expire in <span class=""expiration"">{ExpirationHours} hour(s)</span></li>
                    <li>The link can only be used once</li>
                    <li>If you didn't request this reset, please ignore this email</li>
                    <li>Your password will remain unchanged until you create a new one</li>
                </ul>
            </div>

            <p>If you're having trouble clicking the button, you can also use this reset token:</p>
            <div class=""token-box"">{ResetToken}</div>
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
WorkHub - Password Reset Request

Hello {UserName},

We received a request to reset the password for your WorkHub account ({Email}).

To reset your password, please visit:
{ResetUrl}

Or use this reset token:
{ResetToken}

SECURITY NOTICE:
- This link will expire in {ExpirationHours} hour(s)
- The link can only be used once
- If you didn't request this reset, please ignore this email
- Your password will remain unchanged until you create a new one

This is an automated message from WorkHub.
© 2025 WorkHub. All rights reserved.
";
}

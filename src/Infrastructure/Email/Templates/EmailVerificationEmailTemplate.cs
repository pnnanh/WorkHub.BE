namespace Infrastructure.Email.Templates;

/// <summary>
/// Email template for email address verification
/// </summary>
public sealed class EmailVerificationEmailTemplate
{
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public string VerificationUrl { get; init; } = string.Empty;
    public string VerificationToken { get; init; } = string.Empty;

    public string Subject => "Verify Your WorkHub Email Address";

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
            color: #ffffff !important;
            text-decoration: none;
            padding: 14px 32px;
            border-radius: 6px;
            font-weight: 600;
            text-align: center;
            margin: 20px 0;
        }}
        .token-box {{
            background-color: #F3F4F6;
            border: 1px solid #E5E7EB;
            border-radius: 6px;
            padding: 16px;
            margin: 20px 0;
            font-family: 'Courier New', monospace;
            font-size: 13px;
            word-break: break-all;
            color: #374151;
        }}
        .footer {{
            margin-top: 40px;
            padding-top: 20px;
            border-top: 1px solid #E5E7EB;
            text-align: center;
            color: #9CA3AF;
            font-size: 14px;
        }}
        .warning {{
            background-color: #FEF3C7;
            border: 1px solid #F59E0B;
            border-radius: 6px;
            padding: 12px 16px;
            margin: 20px 0;
            font-size: 14px;
            color: #92400E;
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <div class=""logo"">WorkHub</div>
            <h1 class=""title"">Verify Your Email Address</h1>
        </div>

        <div class=""content"">
            <p>Hi <strong>{UserName}</strong>,</p>
            <p>Thank you for registering with WorkHub! Please verify your email address to activate your account.</p>
            <p>Click the button below to complete your verification:</p>
        </div>

        <div style=""text-align: center;"">
            <a href=""{VerificationUrl}"" class=""button"">Verify Email Address</a>
        </div>

        <div class=""content"">
            <p>Or copy and paste this link into your browser:</p>
            <div class=""token-box"">{VerificationUrl}</div>

            <p>If the button above doesn't work, you can also verify manually using your user id and token:</p>
            <div class=""token-box""><strong>User ID:</strong> {UserId}</div>
            <div class=""token-box""><strong>Token:</strong> {VerificationToken}</div>
        </div>

        <div class=""warning"">
            ⚠️ This link will expire in <strong>24 hours</strong>. If you did not create an account, you can safely ignore this email.
        </div>

        <div class=""footer"">
            <p>© {DateTime.UtcNow.Year} WorkHub. All rights reserved.</p>
            <p>If you have any issues, contact us at <a href=""mailto:support@workhub.com"">support@workhub.com</a></p>
        </div>
    </div>
</body>
</html>";
}

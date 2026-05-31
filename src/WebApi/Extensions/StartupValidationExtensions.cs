namespace WebApi.Extensions;

public static class StartupValidationExtensions
{
    /// <summary>
    /// Validates that all required configuration settings are present at startup.
    /// Throws if any critical setting is missing, preventing the app from running misconfigured.
    /// </summary>
    public static IHost ValidateStartupConfiguration(this IHost host)
    {
        var config = host.Services.GetRequiredService<IConfiguration>();
        var env = host.Services.GetRequiredService<IHostEnvironment>();
        var errors = new List<string>();

        // Database connection string is always required
        ValidateRequired(config, "ConnectionStrings:DefaultConnection", errors);

        // JWT settings are required for auth
        ValidateRequired(config, "Jwt:SecretKey", errors);
        ValidateRequired(config, "Jwt:Issuer", errors);
        ValidateRequired(config, "Jwt:Audience", errors);

        if (env.IsProduction())
        {
            // Email config is required in production
            ValidateRequired(config, "Email:SmtpHost", errors);
            ValidateRequired(config, "Email:SmtpUsername", errors);
            ValidateRequired(config, "Email:FromEmail", errors);

            // CORS origin must be set in production
            ValidateRequired(config, "Cors:AllowedOrigins", errors);
        }

        if (errors.Count > 0)
        {
            var message = "Startup configuration validation failed:\n" +
                          string.Join("\n", errors.Select(e => $"  - {e}"));
            throw new InvalidOperationException(message);
        }

        return host;
    }

    private static void ValidateRequired(IConfiguration config, string key, List<string> errors)
    {
        var value = config[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"Missing required configuration: '{key}'");
        }
    }
}

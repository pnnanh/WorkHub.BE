namespace Infrastructure.Configuration;

/// <summary>
/// Application-wide configuration settings for URLs and endpoints
/// </summary>
public sealed class ApplicationSettings
{
    public const string SectionName = "Application";

    /// <summary>
    /// Base URL of the frontend application
    /// </summary>
    public string FrontendUrl { get; init; } = "https://workhub.com";

    /// <summary>
    /// Base URL of the API
    /// </summary>
    public string ApiUrl { get; init; } = "https://api.workhub.com";

    /// <summary>
    /// Login page URL (relative to FrontendUrl or absolute)
    /// </summary>
    public string LoginPath { get; init; } = "/auth/login";

    /// <summary>
    /// Password reset page URL (relative to FrontendUrl or absolute)
    /// </summary>
    public string ResetPasswordPath { get; init; } = "/auth/reset-password";

    /// <summary>
    /// Email verification page URL (relative to FrontendUrl or absolute)
    /// </summary>
    public string VerifyEmailPath { get; init; } = "/auth/verify-email";

    /// <summary>
    /// Gets the full login URL
    /// </summary>
    public string GetLoginUrl() => CombineUrl(FrontendUrl, LoginPath);

    /// <summary>
    /// Gets the full password reset URL with optional token
    /// </summary>
    public string GetResetPasswordUrl(string? token = null)
    {
        var url = CombineUrl(FrontendUrl, ResetPasswordPath);
        return string.IsNullOrEmpty(token) ? url : $"{url}?token={Uri.EscapeDataString(token)}";
    }

    /// <summary>
    /// Gets the full email verification URL with optional user and token parameters
    /// </summary>
    public string GetVerifyEmailUrl(Guid? userId = null, string? token = null)
    {
        var url = CombineUrl(FrontendUrl, VerifyEmailPath);

        var query = new List<string>();

        if (userId.HasValue)
        {
            query.Add($"userId={Uri.EscapeDataString(userId.Value.ToString())}");
        }

        if (!string.IsNullOrEmpty(token))
        {
            query.Add($"token={Uri.EscapeDataString(token)}");
        }

        return query.Count == 0 ? url : $"{url}?{string.Join("&", query)}";
    }

    private static string CombineUrl(string baseUrl, string path)
    {
        if (Uri.IsWellFormedUriString(path, UriKind.Absolute))
            return path;

        baseUrl = baseUrl.TrimEnd('/');
        path = path.TrimStart('/');
        return $"{baseUrl}/{path}";
    }
}

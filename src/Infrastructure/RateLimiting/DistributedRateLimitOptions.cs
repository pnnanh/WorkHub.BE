namespace Infrastructure.RateLimiting;

/// <summary>
/// Configuration options for distributed rate limiting
/// </summary>
public sealed class DistributedRateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>
    /// Enable distributed rate limiting (requires Redis)
    /// </summary>
    public bool EnableDistributed { get; set; } = true;

    /// <summary>
    /// Default requests per minute for general API endpoints
    /// </summary>
    public int DefaultRequestsPerMinute { get; set; } = 100;

    /// <summary>
    /// Requests per minute for authentication endpoints (login, register)
    /// </summary>
    public int AuthRequestsPerMinute { get; set; } = 10;

    /// <summary>
    /// Requests per minute for password reset endpoints
    /// </summary>
    public int PasswordResetRequestsPerMinute { get; set; } = 5;

    /// <summary>
    /// Requests per minute for file upload endpoints
    /// </summary>
    public int FileUploadRequestsPerMinute { get; set; } = 20;

    /// <summary>
    /// Requests per minute for search endpoints
    /// </summary>
    public int SearchRequestsPerMinute { get; set; } = 30;

    /// <summary>
    /// Requests per minute for real-time messaging (chat)
    /// </summary>
    public int ChatRequestsPerMinute { get; set; } = 60;

    /// <summary>
    /// Whether to include user ID in rate limit key (per-user limiting)
    /// </summary>
    public bool EnablePerUserLimiting { get; set; } = true;

    /// <summary>
    /// Whether to include IP address in rate limit key
    /// </summary>
    public bool EnablePerIpLimiting { get; set; } = true;

    /// <summary>
    /// IP addresses to exclude from rate limiting
    /// </summary>
    public List<string> WhitelistedIps { get; set; } = new();

    /// <summary>
    /// User IDs to exclude from rate limiting (e.g., service accounts)
    /// </summary>
    public List<string> WhitelistedUserIds { get; set; } = new();
}

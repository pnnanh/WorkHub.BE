namespace WebApi.Extensions;

public static class KestrelExtensions
{
    public static IWebHostBuilder ConfigureKestrelOptions(this IWebHostBuilder webHost, IConfiguration configuration)
    {
        var maxRequestBodySizeMb = configuration.GetValue<long?>("KestrelLimits:MaxRequestBodySizeMb") ?? 100;
        var maxConcurrentConnections = configuration.GetValue<long?>("KestrelLimits:MaxConcurrentConnections") ?? 5000;
        var maxConcurrentUpgradedConnections = configuration.GetValue<long?>("KestrelLimits:MaxConcurrentUpgradedConnections") ?? 5000;
        var keepAliveTimeoutSeconds = configuration.GetValue<int?>("KestrelLimits:KeepAliveTimeoutSeconds") ?? 120;
        var requestHeadersTimeoutSeconds = configuration.GetValue<int?>("KestrelLimits:RequestHeadersTimeoutSeconds") ?? 30;

        return webHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = maxRequestBodySizeMb * 1024 * 1024;
            options.Limits.MaxConcurrentConnections = maxConcurrentConnections;
            options.Limits.MaxConcurrentUpgradedConnections = maxConcurrentUpgradedConnections;
            options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(keepAliveTimeoutSeconds);
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(requestHeadersTimeoutSeconds);
        });
    }
}

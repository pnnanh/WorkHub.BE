namespace WebApi.Extensions;

public static class KestrelExtensions
{
    public static IWebHostBuilder ConfigureKestrelOptions(this IWebHostBuilder webHost)
    {
        return webHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = 100 * 1024 * 1024; // 100 MB
            options.Limits.MaxConcurrentConnections = 1000;
            options.Limits.MaxConcurrentUpgradedConnections = 1000;
            options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
        });
    }
}

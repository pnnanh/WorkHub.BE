using StackExchange.Redis;
using Microsoft.AspNetCore.SignalR;
using WebApi.Realtime;

namespace WebApi.Extensions;

public static class CachingExtensions
{
    public static IServiceCollection AddCachingAndSignalR(
        this IServiceCollection services,
        IConfiguration configuration,
        ILoggingBuilder logging)
    {
        services.AddSingleton<IHubFilter, HubRateLimitingFilter>();

        var redisConnection = configuration.GetConnectionString("Redis");

        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "WorkHub:";
            });

            services.AddSingleton<IConnectionMultiplexer>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<IConnectionMultiplexer>>();

                var config = ConfigurationOptions.Parse(redisConnection);
                config.ReconnectRetryPolicy = new ExponentialRetry(
                    deltaBackOffMilliseconds: 5_000,
                    maxDeltaBackOffMilliseconds: 60_000);

                var multiplexer = ConnectionMultiplexer.Connect(config);

                multiplexer.ConnectionFailed += (_, args) =>
                    logger.LogWarning(
                        args.Exception,
                        "Redis connection failed. Endpoint: {Endpoint}, FailureType: {FailureType}",
                        args.EndPoint,
                        args.FailureType);

                multiplexer.ConnectionRestored += (_, args) =>
                    logger.LogInformation(
                        "Redis connection restored. Endpoint: {Endpoint}",
                        args.EndPoint);

                return multiplexer;
            });

            services.AddSignalR(options =>
                {
                    options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
                    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                    options.MaximumReceiveMessageSize = 64 * 1024;
                    options.StreamBufferCapacity = 20;
                })
                .AddStackExchangeRedis(redisConnection, options =>
                {
                    options.Configuration.ChannelPrefix = RedisChannel.Literal("WorkHub");
                });
        }
        else
        {
            services.AddDistributedMemoryCache();
            services.AddSignalR(options =>
            {
                options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
                options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                options.MaximumReceiveMessageSize = 64 * 1024;
                options.StreamBufferCapacity = 20;
            });
            logging.AddConsole().SetMinimumLevel(LogLevel.Warning);
            logging.AddDebug();
        }

        return services;
    }
}

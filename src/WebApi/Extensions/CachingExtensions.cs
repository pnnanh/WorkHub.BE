using StackExchange.Redis;

namespace WebApi.Extensions;

public static class CachingExtensions
{
    public static IServiceCollection AddCachingAndSignalR(
        this IServiceCollection services,
        IConfiguration configuration,
        ILoggingBuilder logging)
    {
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

            services.AddSignalR()
                .AddStackExchangeRedis(redisConnection, options =>
                {
                    options.Configuration.ChannelPrefix = RedisChannel.Literal("WorkHub");
                });
        }
        else
        {
            services.AddDistributedMemoryCache();
            services.AddSignalR();
            logging.AddConsole().SetMinimumLevel(LogLevel.Warning);
            logging.AddDebug();
        }

        return services;
    }
}

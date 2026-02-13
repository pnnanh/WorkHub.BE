namespace Infrastructure.Messaging;

/// <summary>
/// Configuration options for RabbitMQ messaging
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// Whether RabbitMQ messaging is enabled
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// RabbitMQ host name
    /// </summary>
    public string HostName { get; set; } = "localhost";

    /// <summary>
    /// RabbitMQ port
    /// </summary>
    public int Port { get; set; } = 5672;

    /// <summary>
    /// RabbitMQ username
    /// </summary>
    public string UserName { get; set; } = "guest";

    /// <summary>
    /// RabbitMQ password
    /// </summary>
    public string Password { get; set; } = "guest";

    /// <summary>
    /// Virtual host
    /// </summary>
    public string VirtualHost { get; set; } = "/";

    /// <summary>
    /// Exchange name for events
    /// </summary>
    public string EventsExchange { get; set; } = "workhub.events";

    /// <summary>
    /// Exchange name for commands
    /// </summary>
    public string CommandsExchange { get; set; } = "workhub.commands";

    /// <summary>
    /// Exchange name for delayed messages
    /// </summary>
    public string DelayedExchange { get; set; } = "workhub.delayed";

    /// <summary>
    /// Prefetch count for consumers
    /// </summary>
    public ushort PrefetchCount { get; set; } = 10;

    /// <summary>
    /// Number of retry attempts for failed messages
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Delay between retry attempts
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Whether to use publisher confirms
    /// </summary>
    public bool EnablePublisherConfirms { get; set; } = true;

    /// <summary>
    /// Connection string (alternative to individual settings)
    /// Format: amqp://user:pass@host:port/vhost
    /// </summary>
    public string? ConnectionString { get; set; }
}

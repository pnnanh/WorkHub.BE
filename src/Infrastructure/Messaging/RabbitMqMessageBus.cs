using BuildingBlocks.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Messaging;

/// <summary>
/// RabbitMQ implementation of the message bus
/// </summary>
public sealed class RabbitMqMessageBus : IMessageBus, IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqMessageBus> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private bool _disposed;

    public RabbitMqMessageBus(
        IConnection connection,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqMessageBus> logger)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        // Create channel and declare exchanges
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();
        InitializeExchangesAsync().GetAwaiter().GetResult();
    }

    private async Task InitializeExchangesAsync()
    {
        // Events exchange - topic for pub/sub
        await _channel.ExchangeDeclareAsync(
            exchange: _options.EventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        // Commands exchange - direct for point-to-point
        await _channel.ExchangeDeclareAsync(
            exchange: _options.CommandsExchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false);

        _logger.LogInformation(
            "RabbitMQ exchanges initialized: {EventsExchange}, {CommandsExchange}",
            _options.EventsExchange,
            _options.CommandsExchange);
    }

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) 
        where T : class
    {
        var routingKey = GetRoutingKey<T>();
        await PublishAsync(message, routingKey, cancellationToken);
    }

    public async Task PublishAsync<T>(T message, string routingKey, CancellationToken cancellationToken = default) 
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMqMessageBus));

        var exchange = message is IntegrationCommand 
            ? _options.CommandsExchange 
            : _options.EventsExchange;

        var json = JsonSerializer.Serialize(message, _jsonOptions);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            DeliveryMode = DeliveryModes.Persistent,
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            Type = typeof(T).FullName,
            Headers = new Dictionary<string, object?>
            {
                ["x-message-type"] = typeof(T).Name,
                ["x-created-at"] = DateTimeOffset.UtcNow.ToString("O")
            }
        };

        await _channel.BasicPublishAsync(
            exchange: exchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogDebug(
            "Published {MessageType} to {Exchange} with routing key {RoutingKey}",
            typeof(T).Name, exchange, routingKey);
    }

    public async Task PublishWithDelayAsync<T>(T message, TimeSpan delay, CancellationToken cancellationToken = default) 
        where T : class
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMqMessageBus));

        var routingKey = GetRoutingKey<T>();
        var exchange = message is IntegrationCommand 
            ? _options.CommandsExchange 
            : _options.EventsExchange;

        var json = JsonSerializer.Serialize(message, _jsonOptions);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            DeliveryMode = DeliveryModes.Persistent,
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString(),
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            Type = typeof(T).FullName,
            Headers = new Dictionary<string, object?>
            {
                ["x-message-type"] = typeof(T).Name,
                ["x-created-at"] = DateTimeOffset.UtcNow.ToString("O"),
                ["x-delay"] = (int)delay.TotalMilliseconds,
                ["x-target-exchange"] = exchange,
                ["x-target-routing-key"] = routingKey
            }
        };

        // Publish to delayed exchange (requires rabbitmq_delayed_message_exchange plugin)
        // Or implement using dead-letter exchange with TTL
        await _channel.BasicPublishAsync(
            exchange: _options.DelayedExchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogDebug(
            "Published delayed {MessageType} with {Delay}ms delay",
            typeof(T).Name, delay.TotalMilliseconds);
    }

    private static string GetRoutingKey<T>() where T : class
    {
        var typeName = typeof(T).Name;
        // Convert PascalCase to kebab-case for routing key
        return string.Concat(typeName.Select((c, i) =>
            i > 0 && char.IsUpper(c) ? $".{char.ToLower(c)}" : char.ToLower(c).ToString()));
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            await _channel.CloseAsync();
            await _connection.CloseAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error disposing RabbitMQ connection");
        }
    }
}

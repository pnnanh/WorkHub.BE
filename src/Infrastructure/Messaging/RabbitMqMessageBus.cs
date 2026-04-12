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
    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private IChannel? _channel;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqMessageBus> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;
    private bool _disposed;

    public RabbitMqMessageBus(
        IRabbitMqConnectionProvider connectionProvider,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqMessageBus> logger)
    {
        _connectionProvider = connectionProvider ?? throw new ArgumentNullException(nameof(connectionProvider));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    private async Task<IChannel> EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized && _channel is not null)
            return _channel;

        await _initializeLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized && _channel is not null)
                return _channel;

            var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);
            _channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
            await InitializeExchangesAsync(_channel, cancellationToken);
            _initialized = true;

            return _channel;
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    private async Task InitializeExchangesAsync(IChannel channel, CancellationToken cancellationToken)
    {
        // Events exchange - topic for pub/sub
        await channel.ExchangeDeclareAsync(
            exchange: _options.EventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Commands exchange - direct for point-to-point
        await channel.ExchangeDeclareAsync(
            exchange: _options.CommandsExchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Delayed exchange for deferred delivery.
        await channel.ExchangeDeclareAsync(
            exchange: _options.DelayedExchange,
            type: "x-delayed-message",
            durable: true,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-delayed-type"] = ExchangeType.Topic },
            cancellationToken: cancellationToken);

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
        var channel = await EnsureInitializedAsync(cancellationToken);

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

        await channel.BasicPublishAsync(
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
        var channel = await EnsureInitializedAsync(cancellationToken);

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
        await channel.BasicPublishAsync(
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
            if (_channel is not null)
            {
                await _channel.CloseAsync();
            }
            _initializeLock.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error disposing RabbitMQ connection");
        }
    }
}

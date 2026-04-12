using BuildingBlocks.Messaging;
using BuildingBlocks.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Messaging;

/// <summary>
/// Generic RabbitMQ consumer background service that processes messages of type TMessage.
/// Implements retry logic, dead-letter handling, and proper acknowledgment.
/// </summary>
/// <typeparam name="TMessage">The type of message to consume</typeparam>
public sealed class RabbitMqConsumerService<TMessage> : BackgroundService
    where TMessage : class
{
    private readonly IRabbitMqConnectionProvider _connectionProvider;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RabbitMqConsumerService<TMessage>> _logger;
    private readonly RabbitMqOptions _options;
    private readonly string _queueName;
    private readonly string _routingKey;
    private IChannel? _channel;

    public RabbitMqConsumerService(
        IRabbitMqConnectionProvider connectionProvider,
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumerService<TMessage>> logger)
    {
        _connectionProvider = connectionProvider ?? throw new ArgumentNullException(nameof(connectionProvider));
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _routingKey = GetRoutingKey();
        _queueName = $"workhub.{_routingKey}";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Starting RabbitMQ consumer for {MessageType} on queue {QueueName}",
            typeof(TMessage).Name, _queueName);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await InitializeChannelAsync(stoppingToken);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex,
                        "RabbitMQ consumer initialization failed for {MessageType}. Retrying in 10 seconds...",
                        typeof(TMessage).Name);
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
            }

            if (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            await StartConsumingAsync(stoppingToken);

            // Keep running until cancellation
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("RabbitMQ consumer for {MessageType} is stopping", typeof(TMessage).Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in RabbitMQ consumer for {MessageType}", typeof(TMessage).Name);
            throw new InvalidOperationException(
                ErrorCodes.GeneralInternalError,
                ex);
        }
    }

    private async Task InitializeChannelAsync(CancellationToken cancellationToken)
    {
        var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);
        _channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // Set prefetch count for fair dispatch
        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        // Declare dead-letter exchange
        var dlxExchange = $"{_options.EventsExchange}.dlx";
        await _channel.ExchangeDeclareAsync(
            exchange: dlxExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Declare dead-letter queue
        var dlqName = $"{_queueName}.dlq";
        await _channel.QueueDeclareAsync(
            queue: dlqName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await _channel.QueueBindAsync(
            queue: dlqName,
            exchange: dlxExchange,
            routingKey: _routingKey,
            cancellationToken: cancellationToken);

        // Declare main queue with dead-letter configuration
        var queueArgs = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = dlxExchange,
            ["x-dead-letter-routing-key"] = _routingKey
        };

        await _channel.QueueDeclareAsync(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs,
            cancellationToken: cancellationToken);

        // Ensure main events exchange exists before binding
        await _channel.ExchangeDeclareAsync(
            exchange: _options.EventsExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        // Ensure delayed exchange exists for deferred message delivery.
        await _channel.ExchangeDeclareAsync(
            exchange: _options.DelayedExchange,
            type: "x-delayed-message",
            durable: true,
            autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-delayed-type"] = ExchangeType.Topic },
            cancellationToken: cancellationToken);

        // Bind to events exchange
        await _channel.QueueBindAsync(
            queue: _queueName,
            exchange: _options.EventsExchange,
            routingKey: _routingKey,
            cancellationToken: cancellationToken);

        _logger.LogDebug(
            "Initialized channel for {MessageType}: Queue={QueueName}, RoutingKey={RoutingKey}",
            typeof(TMessage).Name, _queueName, _routingKey);
    }

    private async Task StartConsumingAsync(CancellationToken cancellationToken)
    {
        if (_channel == null)
            throw new InvalidOperationException(ErrorCodes.GeneralInternalError);

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (sender, ea) =>
        {
            var messageId = ea.BasicProperties?.MessageId ?? Guid.NewGuid().ToString();
            var retryCount = GetRetryCount(ea.BasicProperties);

            using var scope = _logger.BeginScope(new Dictionary<string, object>
            {
                ["MessageId"] = messageId,
                ["MessageType"] = typeof(TMessage).Name,
                ["RetryCount"] = retryCount
            });

            try
            {
                await ProcessMessageWithRetryAsync(ea, cancellationToken);
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken);

                _logger.LogDebug("Successfully processed message {MessageId}", messageId);
            }
            catch (Exception ex)
            {
                await HandleFailureAsync(ea, ex, retryCount, cancellationToken);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: _queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Started consuming messages from queue {QueueName}", _queueName);
    }

    private async Task ProcessMessageAsync(BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var body = ea.Body.ToArray();
        var json = Encoding.UTF8.GetString(body);

        var message = JsonSerializer.Deserialize<TMessage>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (message == null)
        {
            throw new InvalidOperationException(ErrorCodes.GeneralBadRequest);
        }

        using var scope = _scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetService<IMessageConsumer<TMessage>>();

        if (handler == null)
        {
            _logger.LogWarning(
                "No handler registered for message type {MessageType}",
                typeof(TMessage).Name);
            return;
        }

        await handler.HandleAsync(message, cancellationToken);
    }

    private async Task ProcessMessageWithRetryAsync(BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var attempts = Math.Max(1, _options.MaxRetryAttempts);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                await ProcessMessageAsync(ea, cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < attempts)
            {
                lastException = ex;
                var delayMs = (int)Math.Min(30000, _options.RetryDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
                _logger.LogWarning(ex,
                    "Retrying message {MessageId} in {DelayMs}ms (attempt {Attempt}/{MaxAttempts})",
                    ea.BasicProperties?.MessageId,
                    delayMs,
                    attempt + 1,
                    attempts);
                await Task.Delay(delayMs, cancellationToken);
            }
            catch (Exception ex)
            {
                lastException = ex;
                break;
            }
        }

        throw lastException ?? new InvalidOperationException(ErrorCodes.GeneralInternalError);
    }

    private async Task HandleFailureAsync(
        BasicDeliverEventArgs ea,
        Exception exception,
        int retryCount,
        CancellationToken cancellationToken)
    {
        var messageId = ea.BasicProperties?.MessageId ?? "unknown";

        if (retryCount >= _options.MaxRetryAttempts)
        {
            _logger.LogError(
                exception,
                "Message {MessageId} exceeded max retry attempts ({MaxRetries}). Moving to DLQ.",
                messageId, _options.MaxRetryAttempts);

            // Reject without requeue - will go to DLQ
            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Error processing message {MessageId}. Sending to DLQ to avoid retry storm.",
                messageId);

            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken);
        }
    }

    private static int GetRetryCount(IReadOnlyBasicProperties? properties)
    {
        if (properties?.Headers == null)
            return 0;

        if (properties.Headers.TryGetValue("x-retry-count", out var value) && value is int count)
            return count;

        // Check for x-death header (standard RabbitMQ dead-letter header)
        if (properties.Headers.TryGetValue("x-death", out var death) && death is List<object> deathList)
            return deathList.Count;

        return 0;
    }

    private static string GetRoutingKey()
    {
        var typeName = typeof(TMessage).Name;
        // Convert PascalCase to kebab-case style routing key
        return string.Concat(typeName.Select((c, i) =>
            i > 0 && char.IsUpper(c) ? $".{char.ToLower(c)}" : char.ToLower(c).ToString()));
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping RabbitMQ consumer for {MessageType}", typeof(TMessage).Name);

        if (_channel != null)
        {
            await _channel.CloseAsync(cancellationToken);
            _channel.Dispose();
        }

        await base.StopAsync(cancellationToken);
    }
}

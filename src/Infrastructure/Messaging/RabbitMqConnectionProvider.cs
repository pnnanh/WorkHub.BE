using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Infrastructure.Messaging;

public sealed class RabbitMqConnectionProvider : IRabbitMqConnectionProvider, IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqConnectionProvider> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;
    private bool _disposed;

    public RabbitMqConnectionProvider(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConnectionProvider> logger)
    {
        var rabbitOptions = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _factory = new ConnectionFactory
        {
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
            TopologyRecoveryEnabled = true
        };

        if (!string.IsNullOrEmpty(rabbitOptions.ConnectionString))
        {
            _factory.Uri = new Uri(rabbitOptions.ConnectionString);
        }
        else
        {
            _factory.HostName = rabbitOptions.HostName;
            _factory.Port = rabbitOptions.Port;
            _factory.UserName = rabbitOptions.UserName;
            _factory.Password = rabbitOptions.Password;
            _factory.VirtualHost = rabbitOptions.VirtualHost;
        }
    }

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, nameof(RabbitMqConnectionProvider));

        if (_connection?.IsOpen == true)
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_connection?.IsOpen == true)
            {
                return _connection;
            }

            _connection?.Dispose();
            _connection = null;

            const int maxAttempts = 3;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    _logger.LogInformation("Attempting to connect to RabbitMQ (attempt {Attempt}/{MaxAttempts})...", attempt, maxAttempts);
                    _connection = await _factory.CreateConnectionAsync(cancellationToken: cancellationToken);
                    _logger.LogInformation("Successfully connected to RabbitMQ.");
                    return _connection;
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    _logger.LogWarning(ex, "Failed to connect to RabbitMQ on attempt {Attempt}/{MaxAttempts}", attempt, maxAttempts);
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                }
            }

            throw new InvalidOperationException(BuildingBlocks.Results.ErrorCodes.MessagingRabbitMqConnectionFailed);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _connectionLock.WaitAsync();
        try
        {
            if (_connection is not null)
            {
                await _connection.CloseAsync();
                _connection.Dispose();
                _connection = null;
            }
        }
        finally
        {
            _connectionLock.Release();
            _connectionLock.Dispose();
        }
    }
}

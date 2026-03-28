using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace WebApi.HealthChecks;

/// <summary>
/// Health check for RabbitMQ connection
/// </summary>
public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var connectionString = _configuration.GetConnectionString("RabbitMQ");
            
            if (string.IsNullOrEmpty(connectionString))
            {
                return HealthCheckResult.Degraded("RabbitMQ connection string not configured");
            }

            var factory = new ConnectionFactory
            {
                Uri = new Uri(connectionString),
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
            };

            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            // Check if we can declare a queue (test connection)
            var queueName = "health-check-queue";
            await channel.QueueDeclareAsync(
                queue: queueName,
                durable: false,
                exclusive: true,
                autoDelete: true,
                arguments: null);

            await channel.QueueDeleteAsync(queueName);

            return HealthCheckResult.Healthy("RabbitMQ is healthy", new Dictionary<string, object>
            {
                { "host", factory.HostName },
                { "port", factory.Port }
            });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("RabbitMQ is unhealthy", ex, new Dictionary<string, object>
            {
                { "error", ex.Message }
            });
        }
    }
}

/// <summary>
/// Health check for SendGrid API
/// </summary>
public class SendGridHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public SendGridHealthCheck(IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKey = _configuration["Email:SendGridApiKey"];
            
            if (string.IsNullOrEmpty(apiKey))
            {
                return HealthCheckResult.Degraded("SendGrid API key not configured");
            }

            // Verify API key by making a simple API call
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.sendgrid.com/v3/user/profile");
            request.Headers.Add("Authorization", $"Bearer {apiKey}");

            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Healthy("SendGrid API is accessible");
            }

            return HealthCheckResult.Degraded($"SendGrid API returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SendGrid API is unhealthy", ex, new Dictionary<string, object>
            {
                { "error", ex.Message }
            });
        }
    }
}

/// <summary>
/// Health check for Elasticsearch connection
/// </summary>
public class ElasticsearchHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public ElasticsearchHealthCheck(IConfiguration configuration, IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var elasticsearchUrl = _configuration["Elasticsearch:Uri"]
                ?? _configuration["Elasticsearch:Url"];
            
            if (string.IsNullOrEmpty(elasticsearchUrl))
            {
                return HealthCheckResult.Degraded("Elasticsearch URL not configured");
            }

            // Check cluster health
            var response = await _httpClient.GetAsync($"{elasticsearchUrl}/_cluster/health", cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                return HealthCheckResult.Healthy("Elasticsearch is healthy", new Dictionary<string, object>
                {
                    { "url", elasticsearchUrl },
                    { "health", content }
                });
            }

            return HealthCheckResult.Degraded($"Elasticsearch returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Elasticsearch is unhealthy", ex, new Dictionary<string, object>
            {
                { "error", ex.Message }
            });
        }
    }
}

/// <summary>
/// Health check for SQL Server connection pool
/// </summary>
public class DatabaseConnectionPoolHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;

    public DatabaseConnectionPoolHealthCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            
            using var connection = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            // Get pool statistics
            var poolInfo = connection.RetrieveStatistics();

            return HealthCheckResult.Healthy("Database connection pool is healthy", new Dictionary<string, object>
            {
                { "database", connection.Database },
                { "dataSource", connection.DataSource }
            });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection pool is unhealthy", ex);
        }
    }
}

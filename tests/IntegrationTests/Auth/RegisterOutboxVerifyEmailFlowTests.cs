using BuildingBlocks.Outbox;
using FluentAssertions;
using IntegrationTests.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using Testcontainers.MsSql;

namespace IntegrationTests.Auth;

public sealed class RegisterOutboxVerifyEmailFlowTests
{
    [Fact(DisplayName = "AUTH-INT-01 Register -> Outbox -> VerifyEmail activates user")]
    public async Task Register_Outbox_VerifyEmail_ShouldActivateUser()
    {
        await using var factory = new RealAuthFlowWebApplicationFactory();
        await factory.InitializeAsync();

        if (!factory.IsDockerAvailable)
        {
            return;
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await factory.ApplyMigrationsAsync();

        var email = $"integration-{Guid.NewGuid():N}@workhub.local";

        var registerResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email,
            password = "StrongPass1!",
            firstName = "Integration",
            lastName = "Tester"
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var registerPayload = JsonDocument.Parse(await registerResponse.Content.ReadAsStringAsyncCt());
        var userId = registerPayload.RootElement.GetProperty("userId").GetGuid();

        var pendingDomainEvents = await factory.CountOutboxMessagesAsync(
            aggregateId: userId,
            eventType: "Users.Domain.Events.UserRegisteredDomainEvent",
            processed: false);

        pendingDomainEvents.Should().BeGreaterThan(0);

        await factory.ProcessOutboxAsync();

        var processedDomainEvents = await factory.CountOutboxMessagesAsync(
            aggregateId: userId,
            eventType: "Users.Domain.Events.UserRegisteredDomainEvent",
            processed: true);

        processedDomainEvents.Should().BeGreaterThan(0);

        var verificationToken = await factory.GetUserVerificationTokenAsync(userId);
        verificationToken.Should().NotBeNullOrWhiteSpace();

        var verifyResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/verify-email", new
        {
            userId,
            verificationToken
        });

        verifyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var userState = await factory.GetUserStateAsync(userId);
        userState.Status.Should().Be(1); // Active
        userState.VerificationToken.Should().BeNull();
    }

    [Fact(DisplayName = "AUTH-INT-02 VerifyEmail with invalid token keeps user pending")]
    public async Task Register_Outbox_VerifyEmail_WithInvalidToken_ShouldKeepUserPending()
    {
        await using var factory = new RealAuthFlowWebApplicationFactory();
        await factory.InitializeAsync();

        if (!factory.IsDockerAvailable)
        {
            return;
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await factory.ApplyMigrationsAsync();

        var email = $"integration-invalid-{Guid.NewGuid():N}@workhub.local";

        var registerResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email,
            password = "StrongPass1!",
            firstName = "Integration",
            lastName = "InvalidToken"
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var registerPayload = JsonDocument.Parse(await registerResponse.Content.ReadAsStringAsyncCt());
        var userId = registerPayload.RootElement.GetProperty("userId").GetGuid();

        await factory.ProcessOutboxAsync();

        var actualToken = await factory.GetUserVerificationTokenAsync(userId);
        actualToken.Should().NotBeNullOrWhiteSpace();

        var verifyResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/verify-email", new
        {
            userId,
            verificationToken = "invalid-token-value"
        });

        verifyResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var userState = await factory.GetUserStateAsync(userId);
        userState.Status.Should().Be(0); // Pending
        userState.VerificationToken.Should().Be(actualToken);
    }

    [Fact(DisplayName = "AUTH-INT-03 VerifyEmail twice returns already verified and keeps user active")]
    public async Task Register_Outbox_VerifyEmail_Twice_ShouldReturnAlreadyVerified()
    {
        await using var factory = new RealAuthFlowWebApplicationFactory();
        await factory.InitializeAsync();

        if (!factory.IsDockerAvailable)
        {
            return;
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await factory.ApplyMigrationsAsync();

        var email = $"integration-twice-{Guid.NewGuid():N}@workhub.local";

        var registerResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/register", new
        {
            email,
            password = "StrongPass1!",
            firstName = "Integration",
            lastName = "Twice"
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var registerPayload = JsonDocument.Parse(await registerResponse.Content.ReadAsStringAsyncCt());
        var userId = registerPayload.RootElement.GetProperty("userId").GetGuid();

        await factory.ProcessOutboxAsync();

        var verificationToken = await factory.GetUserVerificationTokenAsync(userId);
        verificationToken.Should().NotBeNullOrWhiteSpace();

        var firstVerifyResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/verify-email", new
        {
            userId,
            verificationToken
        });

        firstVerifyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var secondVerifyResponse = await client.PostAsJsonAsyncCt("/api/v1/auth/verify-email", new
        {
            userId,
            verificationToken
        });

        var secondVerifyBody = await secondVerifyResponse.Content.ReadAsStringAsyncCt();

        secondVerifyResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        secondVerifyBody.Should().Contain("User.AlreadyVerified");

        var userState = await factory.GetUserStateAsync(userId);
        userState.Status.Should().Be(1); // Active
        userState.VerificationToken.Should().BeNull();
    }

    private sealed class RealAuthFlowWebApplicationFactory : WebApplicationFactory<Program>
    {
        private MsSqlContainer? _sqlContainer;

        private string? _connectionString;
        public bool IsDockerAvailable { get; private set; } = true;

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseSetting("ASPNETCORE_ENVIRONMENT", "Testing");

            builder.ConfigureAppConfiguration((_, configurationBuilder) =>
            {
                var connectionString = _connectionString
                    ?? throw new InvalidOperationException("SQL container connection string not initialized");

                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString,
                    ["ConnectionStrings:ReadReplicaConnection"] = connectionString,
                    ["ConnectionStrings:Redis"] = string.Empty,
                    ["RabbitMQ:Enabled"] = "false",
                    ["Elasticsearch:Enabled"] = "false",
                    ["RateLimiting:EnableDistributed"] = "false",
                    ["Session:Enabled"] = "false",
                    ["DisableHttpsRedirection"] = "true",
                    ["Jwt:SecretKey"] = "integration-test-secret-key-minimum-32-characters",
                    ["MediatorMigration:Mode"] = "Adapter",
                    ["Email:SmtpHost"] = string.Empty,
                    ["OpenTelemetry:OtlpEndpoint"] = string.Empty
                };

                configurationBuilder.AddInMemoryCollection(settings);
            });
        }

        public async Task InitializeAsync()
        {
            try
            {
                _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
                    .Build();

                await _sqlContainer.StartAsync(TestContext.Current.CancellationToken);
            }
            catch (DockerUnavailableException)
            {
                IsDockerAvailable = false;
                return;
            }

            _connectionString = $"{_sqlContainer.GetConnectionString()};TrustServerCertificate=True;MultipleActiveResultSets=true";
        }

        public new async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();

            if (_sqlContainer is not null)
            {
                await _sqlContainer.DisposeAsync();
            }
        }

        public async Task ApplyMigrationsAsync()
        {
            using var scope = Services.CreateScope();
            var serviceProvider = scope.ServiceProvider;

            foreach (var dbContext in ResolveRegisteredDbContexts(serviceProvider))
            {
                await dbContext.Database.MigrateAsync(TestContext.Current.CancellationToken);
            }
        }

        public async Task ProcessOutboxAsync()
        {
            using var scope = Services.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<OutboxProcessor>();
            await processor.ProcessAsync(TestContext.Current.CancellationToken);
        }

        public async Task<int> CountOutboxMessagesAsync(Guid aggregateId, string eventType, bool processed)
        {
            await using var connection = new SqlConnection(GetRequiredConnectionString());
            await connection.OpenAsync(TestContext.Current.CancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = $@"
SELECT COUNT(*)
FROM [buildingblocks].[OutboxMessages]
WHERE [AggregateId] = @aggregateId
  AND [EventType] = @eventType
  AND {(processed ? "[ProcessedOnUtc] IS NOT NULL" : "[ProcessedOnUtc] IS NULL")};";

            command.Parameters.AddWithValue("@aggregateId", aggregateId);
            command.Parameters.AddWithValue("@eventType", eventType);

            var result = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
            return Convert.ToInt32(result);
        }

        public async Task<string?> GetUserVerificationTokenAsync(Guid userId)
        {
            await using var connection = new SqlConnection(GetRequiredConnectionString());
            await connection.OpenAsync(TestContext.Current.CancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = @"
SELECT TOP (1) [VerificationToken]
FROM [users].[Users]
WHERE [Id] = @userId;";

            command.Parameters.AddWithValue("@userId", userId);

            var result = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
            return result == DBNull.Value ? null : result?.ToString();
        }

        public async Task<(int Status, string? VerificationToken)> GetUserStateAsync(Guid userId)
        {
            await using var connection = new SqlConnection(GetRequiredConnectionString());
            await connection.OpenAsync(TestContext.Current.CancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = @"
SELECT TOP (1) [Status], [VerificationToken]
FROM [users].[Users]
WHERE [Id] = @userId;";

            command.Parameters.AddWithValue("@userId", userId);

            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            if (!await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                throw new InvalidOperationException($"User '{userId}' was not found in users.Users table");
            }

            var status = reader.GetInt32(0);
            var verificationToken = reader.IsDBNull(1) ? null : reader.GetString(1);
            return (status, verificationToken);
        }

        private static IEnumerable<DbContext> ResolveRegisteredDbContexts(IServiceProvider serviceProvider)
        {
            var dbContextTypes = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic)
                .SelectMany(GetLoadableTypes)
                .Where(t =>
                    t is { IsAbstract: false } &&
                    typeof(DbContext).IsAssignableFrom(t) &&
                    t != typeof(DbContext) &&
                    t.Name.EndsWith("DbContext", StringComparison.Ordinal))
                .OrderBy(t => t.FullName)
                .ToList();

            foreach (var dbContextType in dbContextTypes)
            {
                if (serviceProvider.GetService(dbContextType) is DbContext dbContext)
                {
                    yield return dbContext;
                }
            }
        }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t is not null)!;
            }
        }

        private string GetRequiredConnectionString()
        {
            return _connectionString
                ?? throw new InvalidOperationException("SQL connection string is not initialized");
        }
    }
}
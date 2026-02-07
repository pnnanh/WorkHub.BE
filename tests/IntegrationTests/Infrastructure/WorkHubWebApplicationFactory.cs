using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;

namespace IntegrationTests.Infrastructure;

/// <summary>
/// Custom WebApplicationFactory for integration testing
/// Uses Testcontainers for database isolation
/// </summary>
public class WorkHubWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("IntegrationTest123!")
        .WithCleanUp(true)
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove the existing DbContext configurations
            services.RemoveAll(typeof(DbContextOptions<>));
            
            // Add test database using Testcontainers connection string
            var connectionString = _dbContainer.GetConnectionString();
            
            // Register test database for all DbContexts
            services.AddDbContext<BuildingBlocks.Outbox.OutboxDbContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });
            
            // Override other module DbContexts if needed
            // This ensures isolation for each test run
            
            // Disable email sending in tests
            services.RemoveAll(typeof(global::Infrastructure.Email.IEmailService));
            services.AddScoped<global::Infrastructure.Email.IEmailService, FakeEmailService>();
            
            // Disable background services
            services.RemoveAll(typeof(Microsoft.Extensions.Hosting.IHostedService));
            
            // Use in-memory cache instead of Redis for tests
            services.RemoveAll(typeof(global::Infrastructure.Caching.ICacheService));
            services.AddSingleton<global::Infrastructure.Caching.ICacheService, global::Infrastructure.Caching.InMemoryCacheService>();
            
            services.RemoveAll(typeof(global::Infrastructure.Caching.ITaggedCacheService));
            services.AddSingleton<global::Infrastructure.Caching.ITaggedCacheService, global::Infrastructure.Caching.InMemoryTaggedCacheService>();
        });

        builder.UseEnvironment("Testing");
    }

    public async ValueTask InitializeAsync()
    {
        // Start the database container
        await _dbContainer.StartAsync();
        
        // Run migrations
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BuildingBlocks.Outbox.OutboxDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public new async ValueTask DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}

/// <summary>
/// Fake email service for testing
/// </summary>
public class FakeEmailService : global::Infrastructure.Email.IEmailService
{
    public List<(string To, string Subject, string Body)> SentEmails { get; } = new();

    public Task<global::Infrastructure.Email.EmailResult> SendEmailAsync(
        string to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default)
    {
        SentEmails.Add((to, subject, body));
        return Task.FromResult(global::Infrastructure.Email.EmailResult.SuccessResult(Guid.NewGuid().ToString()));
    }

    public Task<List<global::Infrastructure.Email.EmailResult>> SendEmailAsync(
        string[] to,
        string subject,
        string body,
        bool isHtml = true,
        CancellationToken cancellationToken = default)
    {
        foreach (var recipient in to)
        {
            SentEmails.Add((recipient, subject, body));
        }
        
        return Task.FromResult(to.Select(_ => global::Infrastructure.Email.EmailResult.SuccessResult(Guid.NewGuid().ToString())).ToList());
    }

    public Task<global::Infrastructure.Email.EmailResult> SendTemplateEmailAsync<T>(
        string to,
        string templateName,
        T model,
        CancellationToken cancellationToken = default) where T : class
    {
        SentEmails.Add((to, templateName, typeof(T).Name));
        return Task.FromResult(global::Infrastructure.Email.EmailResult.SuccessResult(Guid.NewGuid().ToString()));
    }

    public Task<global::Infrastructure.Email.EmailResult> SendEmailAsync(
        global::Infrastructure.Email.EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        SentEmails.Add((message.To, message.Subject, message.Body));
        return Task.FromResult(global::Infrastructure.Email.EmailResult.SuccessResult(Guid.NewGuid().ToString()));
    }
}


using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Infrastructure;

/// <summary>
/// Base class for integration tests with common setup and helper methods
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<WorkHubWebApplicationFactory>, IAsyncLifetime
{
    protected readonly WorkHubWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected string? AuthToken;

    protected IntegrationTestBase(WorkHubWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    public virtual ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Authenticate as a test user and set the auth token
    /// </summary>
    protected async Task<string> AuthenticateAsync(string email = "test@example.com", string password = "Test123!")
    {
        var loginRequest = new
        {
            email,
            password
        };

        var response = await Client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // User doesn't exist, register first
            var registerRequest = new
            {
                email,
                password,
                fullName = "Test User"
            };

            var registerResponse = await Client.PostAsJsonAsync("/api/auth/register", registerRequest);
            registerResponse.EnsureSuccessStatusCode();

            // Try login again
            response = await Client.PostAsJsonAsync("/api/auth/login", loginRequest);
        }

        response.EnsureSuccessStatusCode();

        var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();
        AuthToken = loginResult!.AccessToken;

        // Set auth header for subsequent requests
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AuthToken);

        return AuthToken;
    }

    /// <summary>
    /// Execute a scoped action with access to services
    /// </summary>
    protected async Task ExecuteScopeAsync(Func<IServiceProvider, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        await action(scope.ServiceProvider);
    }

    /// <summary>
    /// Execute a scoped action and return a result
    /// </summary>
    protected async Task<T> ExecuteScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        using var scope = Factory.Services.CreateScope();
        return await action(scope.ServiceProvider);
    }

    /// <summary>
    /// Get the fake email service to verify sent emails
    /// </summary>
    protected FakeEmailService GetFakeEmailService()
    {
        using var scope = Factory.Services.CreateScope();
        return (FakeEmailService)scope.ServiceProvider.GetRequiredService<global::Infrastructure.Email.IEmailService>();
    }

    private record LoginResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);
}

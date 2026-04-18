using BuildingBlocks.Cqrs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace IntegrationTests;

internal sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly Func<object, object?> _responseFactory;
    private readonly bool _authenticate;
    private readonly string _role;
    private readonly bool _bypassAuthorization;
    private readonly Action<IServiceCollection>? _configureServices;

    public TestWebApplicationFactory(
        Func<object, object?> responseFactory,
        bool authenticate = true,
        string role = "Admin",
        bool bypassAuthorization = true,
        Action<IServiceCollection>? configureServices = null)
    {
        _responseFactory = responseFactory;
        _authenticate = authenticate;
        _role = role;
        _bypassAuthorization = bypassAuthorization;
        _configureServices = configureServices;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ASPNETCORE_ENVIRONMENT", "Testing");
        builder.UseSetting("DOTNET_ENVIRONMENT", "Testing");
        builder.UseSetting("Jwt:SecretKey", "ThisIsATestJwtSecretKeyWithAtLeast32Chars!");
        builder.UseSetting("Jwt:Issuer", "WorkHub.Tests");
        builder.UseSetting("Jwt:Audience", "WorkHub.Tests.Client");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRequestSender>();
            services.RemoveAll(typeof(IHostedService));
            services.RemoveAll<IAuthenticationSchemeProvider>();

            if (_authenticate && _bypassAuthorization)
            {
                services.RemoveAll<IAuthorizationHandler>();
            }

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
            }).AddScheme<TestAuthenticationOptions, TestAuthHandler>("Test", options =>
            {
                options.Authenticate = _authenticate;
                options.Role = _role;
            });

            if (_authenticate && _bypassAuthorization)
            {
                services.AddSingleton<IAuthorizationHandler, AllowAllAuthorizationHandler>();
            }

            services.AddSingleton<IRequestSender>(new StubSender(_responseFactory));
            _configureServices?.Invoke(services);
        });
    }
}

internal sealed class TestAuthenticationOptions : AuthenticationSchemeOptions
{
    public bool Authenticate { get; set; } = true;
    public string Role { get; set; } = "Admin";
}

internal sealed class TestAuthHandler : AuthenticationHandler<TestAuthenticationOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<TestAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Options.Authenticate)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "integration-user")
        };

        if (!string.IsNullOrWhiteSpace(Options.Role))
        {
            claims.Add(new Claim(ClaimTypes.Role, Options.Role));
        }

        var identity = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "Test");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

internal sealed class AllowAllAuthorizationHandler : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        foreach (var requirement in context.PendingRequirements.ToList())
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

internal sealed class StubSender : IRequestSender
{
    private readonly Func<object, object?> _responseFactory;

    public StubSender(Func<object, object?> responseFactory)
    {
        _responseFactory = responseFactory;
    }

    public Task Send(ICommand command, CancellationToken cancellationToken = default)
    {
        var response = _responseFactory(command);
        return response is Task task ? task : Task.CompletedTask;
    }

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        var response = _responseFactory(command);
        if (response is TResponse typed)
        {
            return Task.FromResult(typed);
        }

        if (response is null)
        {
            throw new InvalidOperationException($"No stubbed response for request type {command.GetType().Name}");
        }

        throw new InvalidOperationException($"Stubbed response type {response.GetType().Name} does not match expected {typeof(TResponse).Name}");
    }

    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        var response = _responseFactory(query);
        if (response is TResponse typed)
        {
            return Task.FromResult(typed);
        }

        if (response is null)
        {
            throw new InvalidOperationException($"No stubbed response for request type {query.GetType().Name}");
        }

        throw new InvalidOperationException($"Stubbed response type {response.GetType().Name} does not match expected {typeof(TResponse).Name}");
    }
}

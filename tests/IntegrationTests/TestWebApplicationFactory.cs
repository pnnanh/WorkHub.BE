using MediatR;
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

    public TestWebApplicationFactory(
        Func<object, object?> responseFactory,
        bool authenticate = true,
        string role = "Admin",
        bool bypassAuthorization = true)
    {
        _responseFactory = responseFactory;
        _authenticate = authenticate;
        _role = role;
        _bypassAuthorization = bypassAuthorization;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ASPNETCORE_ENVIRONMENT", "Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISender>();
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

            services.AddSingleton<ISender>(new StubSender(_responseFactory));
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

internal sealed class StubSender : ISender
{
    private readonly Func<object, object?> _responseFactory;

    public StubSender(Func<object, object?> responseFactory)
    {
        _responseFactory = responseFactory;
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var response = _responseFactory(request);
        if (response is TResponse typed)
        {
            return Task.FromResult(typed);
        }

        if (response is null)
        {
            throw new InvalidOperationException($"No stubbed response for request type {request.GetType().Name}");
        }

        throw new InvalidOperationException($"Stubbed response type {response.GetType().Name} does not match expected {typeof(TResponse).Name}");
    }

    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        var response = _responseFactory(request!);
        return response is Task task ? task : Task.CompletedTask;
    }

    public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_responseFactory(request));
    }

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Streaming is not used in these tests.");
    }

    public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Streaming is not used in these tests.");
    }
}

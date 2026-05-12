using Chat.API;
using Infrastructure;
using Notifications.API;
using Serilog;
using System.Text.Json.Serialization;
using WebApi.Extensions;
using WebApi.Filters;
using WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);

var sentryDsn = builder.Configuration["Sentry:Dsn"] ?? builder.Configuration["Sentry__Dsn"];
if (!string.IsNullOrWhiteSpace(sentryDsn))
{
    builder.WebHost.UseSentry(options =>
    {
        options.Dsn = sentryDsn;
        options.Environment = builder.Environment.EnvironmentName;
        options.Release = typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
        options.TracesSampleRate = builder.Configuration.GetValue<double?>("Sentry:TracesSampleRate") ?? 0.1;
        options.ProfilesSampleRate = builder.Configuration.GetValue<double?>("Sentry:ProfilesSampleRate") ?? 0.05;
        options.AttachStacktrace = true;
        options.SendDefaultPii = false;
        options.MaxBreadcrumbs = 50;
    });
}

// ── Logging ───────────────────────────────────────────────────────────────
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// ── Kestrel ───────────────────────────────────────────────────────────────
builder.WebHost.ConfigureKestrelOptions(builder.Configuration);

// ── Response Compression ──────────────────────────────────────────────────
builder.Services.AddResponseCompressionOptions();

// ── MVC / API Explorer / Swagger ─────────────────────────────────────────
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
    options.Filters.Add<PaginationHeaderFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.CustomSchemaIds(type => type.FullName?.Replace("+", "."));
});

// ── Authentication & Authorization ────────────────────────────────────────
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddPermissionAuthorization();
var disableHttpsRedirection = builder.Configuration.GetValue<bool>("DisableHttpsRedirection");
if (!disableHttpsRedirection)
{
    builder.Services.AddHttpsRedirection(options =>
    {
        options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
        options.HttpsPort = 7117;
    });
}

// ── CORS ──────────────────────────────────────────────────────────────────
builder.Services.AddCorsOptions(builder.Configuration, builder.Environment);

// ── Exception handling ────────────────────────────────────────────────────
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ── Database (Outbox) ─────────────────────────────────────────────────────
builder.Services.AddOutboxDatabase(builder.Configuration);

// ── Caching & SignalR ─────────────────────────────────────────────────────
builder.Services.AddCachingAndSignalR(builder.Configuration, builder.Logging);

// ── Rate Limiting ─────────────────────────────────────────────────────────
builder.Services.Configure<Infrastructure.RateLimiting.DistributedRateLimitOptions>(
    builder.Configuration.GetSection("RateLimiting"));
builder.Services.AddDistributedRateLimiting(builder.Configuration);

// ── Session (optional) ────────────────────────────────────────────────────
var sessionSection = builder.Configuration.GetSection("Session");
var sessionEnabled = sessionSection.GetValue<bool>("Enabled");
if (sessionEnabled)
{
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(sessionSection.GetValue<int>("IdleTimeoutMinutes", 20));
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Name = sessionSection.GetValue<string>("CookieName") ?? ".WorkHub.Session";
    });
}

// ── Infrastructure ────────────────────────────────────────────────────────
builder.Services.AddReadReplicaSupport(builder.Configuration);
builder.Services.AddSearchServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);
var rabbitMqOptions = builder.Configuration.GetSection("RabbitMQ").Get<Infrastructure.Messaging.RabbitMqOptions>();
if (rabbitMqOptions?.Enabled == true)
{
    builder.Services.AddRabbitMqMessaging(builder.Configuration);
}
builder.Services.AddScoped<WebApi.Analytics.IAnalyticsService, WebApi.Analytics.AnalyticsService>();
builder.Services.AddHostedService<Infrastructure.Caching.CacheWarmupHostedService>();
builder.Services.AddScheduledJobScheduling();

// ── Observability (OpenTelemetry) ─────────────────────────────────────────────
builder.Services.AddWorkHubOpenTelemetry(builder.Configuration, builder.Environment);

// ── Domain Modules ────────────────────────────────────────────────────────
builder.Services.AddAllModules(builder.Configuration);

// ── GraphQL ───────────────────────────────────────────────────────────────
builder.Services.AddWorkHubGraphQL(builder.Environment, builder.Configuration);

// ── Request / Response Logging ────────────────────────────────────────────
builder.Services.AddRequestResponseLogging(options =>
{
    options.LogRequestBody = builder.Environment.IsDevelopment();
    options.LogResponseBody = false;
    options.MaxBodyLength = 1000;
});

// ── Health Checks ─────────────────────────────────────────────────────────
builder.Services.AddWorkHubHealthChecks();

// ═════════════════════════════════════════════════════════════════════════
// HTTP Pipeline
// ═════════════════════════════════════════════════════════════════════════
var app = builder.Build();

if (app.Environment.IsProduction())
    app.UseResponseCompression();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseRequestResponseLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WorkHub API V1"));
}

if (!disableHttpsRedirection)
    app.UseHttpsRedirection();
app.UseCors();
app.UseCorrelationId();

if (sessionEnabled)
    app.UseSession();

app.UseMiddleware<MetricsMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();
app.UseAuthentication();
app.UseMiddleware<TokenValidationMiddleware>();
app.UseMiddleware<OrganizationContextMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.MapGraphQL("/graphql")
    .RequireAuthorization()
    .WithOptions(options =>
    {
        options.Tool.Enable = app.Environment.IsDevelopment();
    });

app.MapWorkHubHealthChecks();

app.MapChatHub();
app.MapNotificationHub();

app.ValidateStartupConfiguration();

await app.RunAsync();

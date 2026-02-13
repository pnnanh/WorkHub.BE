using System.Text;
using AuditLog.API;
using Auth.API;
using BuildingBlocks.Outbox;
using BuildingBlocks.Persistence;
using Calendar.API;
using Chat.API;
using FileStorage.API;
using Infrastructure;
using Meetings.API;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Notifications.API;
using Organization.API;
using Serilog;
using StackExchange.Redis;
using Tasks.API;
using Teams.API;
using Users.API;
using WebApi.Extensions;
using WebApi.Filters;
using WebApi.Middlewares;
using Microsoft.FeatureManagement;

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel for security
builder.WebHost.ConfigureKestrel(options =>
{
    // Limit request body size globally (100 MB max)
    options.Limits.MaxRequestBodySize = 100 * 1024 * 1024;
    
    // Limit concurrent connections
    options.Limits.MaxConcurrentConnections = 1000;
    options.Limits.MaxConcurrentUpgradedConnections = 1000;
    
    // Request timeouts
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
});

// Use Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes.Concat(
        new[] { "application/json", "application/graphql-response+json" });
});

builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});

builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.SmallestSize;
});

// Add services to the container with filters
builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
    options.Filters.Add<ValidationFilter>();
    options.Filters.Add<PaginationHeaderFilter>();
});

builder.Services.AddEndpointsApiExplorer();

// Configure Swagger with custom schema ID
builder.Services.AddSwaggerGen(options =>
{
    // Use full name for schema IDs to avoid conflicts
    options.CustomSchemaIds(type => type.FullName?.Replace("+", "."));
});

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey is not configured");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero
    };

    // Add JWT for SignalR
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return System.Threading.Tasks.Task.CompletedTask;
        }
    };
});

// Add Permission-Based Authorization
builder.Services.AddPermissionAuthorization();

// Configure HTTPS Redirection
builder.Services.AddHttpsRedirection(options =>
{
    options.RedirectStatusCode = StatusCodes.Status307TemporaryRedirect;
    options.HttpsPort = 7117;
});

// Add CORS
builder.Services.AddCors(options =>
{
    // Production CORS policy - restrict to specific origins
    options.AddPolicy("Production", policy =>
    {
        policy
            .WithOrigins(
                "https://workhub.example.com",
                "https://app.workhub.example.com",
                "https://admin.workhub.example.com")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .WithExposedHeaders("X-Total-Count", "X-Page-Number", "X-Page-Size");
    });

    // Development CORS policy - more permissive for local development
    options.AddPolicy("Development", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",
                "http://localhost:3001",
                "http://127.0.0.1:3000",
                "http://127.0.0.1:3001")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
            .WithExposedHeaders("X-Total-Count", "X-Page-Number", "X-Page-Size");
    });

    // Set default based on environment
    var corsPolicyName = builder.Environment.IsProduction() ? "Production" : "Development";
    options.DefaultPolicyName = corsPolicyName;
});

// Add Problem Details
builder.Services.AddProblemDetails();

// Add Exception Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Register OutboxDbContext with factory (required by OutboxInterceptor)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection not configured");

builder.Services.AddDbContextFactory<OutboxDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "outbox");
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null);
    });
});

// Also register regular DbContext for repositories
builder.Services.AddDbContext<OutboxDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "outbox");
    });
});

// Register DbContext as OutboxDbContext (for IdempotencyStore and other services)
builder.Services.AddScoped<DbContext>(provider => provider.GetRequiredService<OutboxDbContext>());


// Register OutboxInterceptor (used by all module DbContexts)
builder.Services.AddSingleton<OutboxInterceptor>();

// Add Redis Distributed Cache (required by RedisCacheService)
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "WorkHub:";
    });
    
    // Also register IConnectionMultiplexer for advanced Redis operations
    builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(sp =>
    {
        var configuration = StackExchange.Redis.ConfigurationOptions.Parse(redisConnection);
        return StackExchange.Redis.ConnectionMultiplexer.Connect(configuration);
    });

    // Add SignalR with Redis Backplane for horizontal scaling
    builder.Services.AddSignalR()
        .AddStackExchangeRedis(redisConnection, options =>
        {
            options.Configuration.ChannelPrefix = StackExchange.Redis.RedisChannel.Literal("WorkHub");
        });
}
else
{
    // Fallback to in-memory cache if Redis is not configured
    builder.Services.AddDistributedMemoryCache();
    builder.Services.AddSignalR(); // SignalR without Redis backplane
    builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Warning);
    builder.Logging.AddDebug();
}

// Configure rate limiting options
builder.Services.Configure<Infrastructure.RateLimiting.DistributedRateLimitOptions>(
    builder.Configuration.GetSection("RateLimiting"));

// Add Distributed Rate Limiting (with NoOp fallback when Redis unavailable)
builder.Services.AddDistributedRateLimiting(builder.Configuration);

// Optional Redis-backed session store
var sessionSection = builder.Configuration.GetSection("Session");
var sessionEnabled = sessionSection.GetValue<bool>("Enabled");
if (sessionEnabled)
{
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(sessionSection.GetValue<int>("IdleTimeoutMinutes", 20));
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name = sessionSection.GetValue<string>("CookieName") ?? ".WorkHub.Session";
    });
}

// Add read replica support
builder.Services.AddReadReplicaSupport(builder.Configuration);

// Add Elasticsearch search services (with fallback)
builder.Services.AddSearchServices(builder.Configuration);

// Infrastructure Services (includes CurrentUserService, caching, email, etc.)
builder.Services.AddInfrastructureServices(builder.Configuration);

// Cache warmup background service
builder.Services.AddHostedService<Infrastructure.Caching.CacheWarmupHostedService>();

// Scheduled job scheduling service (used by API/Application layers)
builder.Services.AddScheduledJobScheduling();

// Module Registration
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddOrganizationModule(builder.Configuration);
builder.Services.AddTeamsModule(builder.Configuration);
builder.Services.AddTasksModule(builder.Configuration);
builder.Services.AddCalendarModule(builder.Configuration);
builder.Services.AddMeetingsModule(builder.Configuration);
builder.Services.AddChatModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddFileStorageModule(builder.Configuration);
builder.Services.AddAuditLogModule(builder.Configuration);

// ============================================
// GraphQL Configuration
// ============================================
builder.Services
    .AddGraphQLServer()
    .AddQueryType<WebApi.GraphQL.Queries.Query>()
    .AddMutationType<WebApi.GraphQL.Mutations.Mutation>()
    .AddSubscriptionType<WebApi.GraphQL.Subscriptions.Subscription>()
    // Task Types
    .AddType<WebApi.GraphQL.Types.TaskType>()
    .AddType<WebApi.GraphQL.Types.TaskSearchResultType>()
    // User Types
    .AddType<WebApi.GraphQL.Types.UserType>()
    // Team Types
    .AddType<WebApi.GraphQL.Types.TeamType>()
    // Organization Types
    .AddType<WebApi.GraphQL.Types.OrganizationType>()
    // Meeting Types
    .AddType<WebApi.GraphQL.Types.MeetingType>()
    .AddType<WebApi.GraphQL.Types.MeetingAttendeeType>()
    .AddType<WebApi.GraphQL.Types.AgendaItemType>()
    .AddType<WebApi.GraphQL.Types.ActionItemType>()
    // DataLoaders
    .AddDataLoader<WebApi.GraphQL.DataLoaders.UsersDataLoader>()
    .AddDataLoader<WebApi.GraphQL.DataLoaders.TeamsDataLoader>()
    .AddDataLoader<WebApi.GraphQL.DataLoaders.MeetingsDataLoader>()
    .AddDataLoader<WebApi.GraphQL.DataLoaders.TasksDataLoader>()
    .AddDataLoader<WebApi.GraphQL.DataLoaders.OrganizationsDataLoader>()
    // Features
    .AddFiltering()
    .AddSorting()
    .AddProjections()
    .AddInMemorySubscriptions()
    .ModifyRequestOptions(opt =>
    {
        opt.IncludeExceptionDetails = builder.Environment.IsDevelopment();
        opt.ExecutionTimeout = TimeSpan.FromSeconds(30);
    });


// Register GraphQL event publisher
builder.Services.AddScoped<WebApi.GraphQL.Subscriptions.IGraphQLEventPublisher, 
    WebApi.GraphQL.Subscriptions.GraphQLEventPublisher>();

// Register IRealtimeEventPublisher (abstraction for Application Layer)
builder.Services.AddScoped<BuildingBlocks.Application.Events.IRealtimeEventPublisher>(sp => 
    sp.GetRequiredService<WebApi.GraphQL.Subscriptions.GraphQLEventPublisher>());



// Request/Response Logging
builder.Services.AddRequestResponseLogging(options =>
{
    options.LogRequestBody = builder.Environment.IsDevelopment();
    options.LogResponseBody = false; // Disable in production for performance
    options.MaxBodyLength = 1000;
});

// Enhanced Health Checks
builder.Services.AddHealthChecks()
    .AddCheck<WebApi.HealthChecks.OutboxHealthCheck>("outbox", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.CacheHealthCheck>("cache", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.RateLimitHealthCheck>("ratelimit", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.RabbitMqHealthCheck>("rabbitmq", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.SendGridHealthCheck>("sendgrid", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.ElasticsearchHealthCheck>("elasticsearch", tags: new[] { "ready" })
    .AddCheck<WebApi.HealthChecks.DatabaseConnectionPoolHealthCheck>("database-pool", tags: new[] { "ready" });

var app = builder.Build();

// Configure the HTTP request pipeline

// Response Compression - add early for all responses
// TEMPORARILY DISABLED for debugging - frontend might not handle compressed responses
if (app.Environment.IsProduction())
{
    app.UseResponseCompression();
}

// Security Headers - add early in pipeline
app.UseMiddleware<SecurityHeadersMiddleware>();

// Request/Response Logging - after security headers
app.UseRequestResponseLogging();

// Exception Handler
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "WorkHub API V1");
    });
}

// Configure HTTPS Redirection with specific port
app.UseHttpsRedirection();

app.UseCors();

app.UseCorrelationId();

if (sessionEnabled)
{
    app.UseSession();
}



// Metrics collection
app.UseMiddleware<MetricsMiddleware>();

// Rate Limiting - using distributed Redis-backed rate limiting
app.UseMiddleware<RateLimitingMiddleware>();



app.UseAuthentication();

// Token Validation - after authentication, before authorization
app.UseMiddleware<TokenValidationMiddleware>();

app.UseAuthorization();

app.MapControllers();

// Map GraphQL endpoint with WebSocket support for subscriptions
app.MapGraphQL("/graphql")
    .RequireAuthorization() // Require authentication for GraphQL
    .WithOptions(new HotChocolate.AspNetCore.GraphQLServerOptions
    {
        Tool = 
        {
            Enable = app.Environment.IsDevelopment()
        }
    });

// Enhanced health check endpoints
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds,
                data = e.Value.Data
            }),
            totalDuration = report.TotalDuration.TotalMilliseconds
        });
        await context.Response.WriteAsync(result);
    }
});

// Liveness probe (basic check)
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false // No checks, just returns 200 OK if app is running
});

// Readiness probe (detailed checks)
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Map SignalR Hubs
app.MapChatHub();
app.MapNotificationHub();

await app.RunAsync();

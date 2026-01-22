using System.Text;
using AuditLog.API;
using Auth.API;
using Calendar.API;
using Chat.API;
using FileStorage.API;
using Infrastructure;
using Meetings.API;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Notifications.API;
using Organization.API;
using Serilog;
using Tasks.API;
using Teams.API;
using Users.API;
using WebApi.Extensions;
using WebApi.Filters;
using WebApi.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Use Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add services to the container with filters
builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
    options.Filters.Add<ValidationFilter>();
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

// Health Checks
builder.Services.AddHealthChecks();

// Infrastructure Services (includes CurrentUserService)
builder.Services.AddInfrastructureServices();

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

var app = builder.Build();

// Configure the HTTP request pipeline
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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Map SignalR Hubs
app.MapChatHub();
app.MapNotificationHub();

app.Run();

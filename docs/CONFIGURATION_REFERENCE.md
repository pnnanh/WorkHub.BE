# Configuration Reference

Complete reference for all configuration options in WorkHub Backend.

---

## ?? Table of Contents

1. [Configuration Files](#configuration-files)
2. [Connection Strings](#connection-strings)
3. [JWT Authentication](#jwt-authentication)
4. [Redis Cache](#redis-cache)
5. [Outbox Settings](#outbox-settings)
6. [Scheduled Jobs](#scheduled-jobs)
7. [Session Store](#session-store)
8. [Elasticsearch](#elasticsearch)
9. [Rate Limiting](#rate-limiting)
10. [RabbitMQ](#rabbitmq)
11. [Email Settings](#email-settings)
12. [Logging (Serilog)](#logging-serilog)
13. [CORS Settings](#cors-settings)
14. [Kestrel Server](#kestrel-server)
15. [Environment Variables](#environment-variables)

---

## ?? Configuration Files

| File | Purpose | Environment |
|------|---------|-------------|
| `appsettings.json` | Base configuration | All |
| `appsettings.Development.json` | Development overrides | Development |
| `appsettings.Production.json` | Production settings | Production |
| `appsettings.Staging.json` | Staging settings | Staging |

**Loading Order:**
1. `appsettings.json` (base)
2. `appsettings.{Environment}.json` (overrides)
3. Environment variables (highest priority)
4. Command-line arguments

---

## ?? Connection Strings

### SQL Server

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=WorkHub;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

**Parameters:**

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Server` | SQL Server instance | Required |
| `Database` | Database name | Required |
| `Trusted_Connection` | Use Windows Auth | `True` |
| `User Id` | SQL user (if not Windows Auth) | - |
| `Password` | SQL password | - |
| `TrustServerCertificate` | Trust self-signed certs | `False` |
| `MultipleActiveResultSets` | Allow multiple result sets | `False` |
| `Command Timeout` | Query timeout (seconds) | `30` |
| `Connection Timeout` | Connection timeout (seconds) | `15` |
| `Max Pool Size` | Max connection pool size | `100` |
| `Min Pool Size` | Min connection pool size | `0` |

**Examples:**

```json
// Local development with Windows Auth
"DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Trusted_Connection=True;TrustServerCertificate=True"

// SQL Server with SQL Auth
"DefaultConnection": "Server=db.example.com;Database=WorkHub;User Id=sa;Password=YourPassword;TrustServerCertificate=True"

// Azure SQL
"DefaultConnection": "Server=tcp:workhub.database.windows.net,1433;Database=WorkHub;User ID=admin;Password=YourPassword;Encrypt=True;Connection Timeout=30"
```

---

## ?? JWT Authentication

```json
{
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-minimum-32-characters-long",
    "Issuer": "WorkHub",
    "Audience": "WorkHub.Users",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

**Parameters:**

| Parameter | Description | Default | Constraints |
|-----------|-------------|---------|-------------|
| `SecretKey` | Signing key for JWT | Required | Min 32 characters |
| `Issuer` | Token issuer claim | Required | Must match validation |
| `Audience` | Token audience claim | Required | Must match validation |
| `AccessTokenExpirationMinutes` | Access token lifetime | `15` | Recommended: 5-60 |
| `RefreshTokenExpirationDays` | Refresh token lifetime | `7` | Recommended: 1-30 |

**Security Recommendations:**
- Use at least 256-bit (32+ characters) secret key
- Store secret key in environment variables or Key Vault
- Keep access token expiration short (15-30 minutes)
- Rotate secret keys periodically

---

## ?? Redis Cache

```json
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "WorkHub:",
    "DefaultExpirationMinutes": 30,
    "ConnectTimeout": 5000,
    "SyncTimeout": 5000,
    "AbortOnConnectFail": false
  }
}
```

**Parameters:**

| Parameter | Description | Default |
|-----------|-------------|---------|
| `ConnectionString` | Redis server address | `localhost:6379` |
| `InstanceName` | Key prefix for all cache entries | `WorkHub:` |
| `DefaultExpirationMinutes` | Default cache TTL | `30` |
| `ConnectTimeout` | Connection timeout (ms) | `5000` |
| `SyncTimeout` | Sync operation timeout (ms) | `5000` |
| `AbortOnConnectFail` | Abort if can't connect | `false` |

**Connection String Formats:**

```json
// Local Redis
"ConnectionString": "localhost:6379"

// Redis with password
"ConnectionString": "localhost:6379,password=YourPassword"

// Azure Redis
"ConnectionString": "workhub.redis.cache.windows.net:6380,password=YourAccessKey,ssl=True,abortConnect=False"

// Redis Cluster
"ConnectionString": "redis1:6379,redis2:6379,redis3:6379"

// With multiple options
"ConnectionString": "localhost:6379,password=secret,ssl=False,connectTimeout=5000,syncTimeout=5000"
```

---

## ?? Outbox Settings

```json
{
  "Outbox": {
    "ProcessingIntervalSeconds": 5,
    "BatchSize": 100,
    "MaxRetryAttempts": 5,
    "RetentionDays": 7,
    "CleanupEnabled": true,
    "CleanupIntervalHours": 1
  }
}
```

**Parameters:**

| Parameter | Description | Default | Recommendation |
|-----------|-------------|---------|----------------|
| `ProcessingIntervalSeconds` | Polling interval | `5` | 1-10 seconds |
| `BatchSize` | Messages per batch | `100` | 50-500 |
| `MaxRetryAttempts` | Max retries before poison | `5` | 3-10 |
| `RetentionDays` | Keep processed messages | `7` | 7-30 days |
| `CleanupEnabled` | Auto-cleanup old messages | `true` | Keep enabled |
| `CleanupIntervalHours` | Cleanup frequency | `1` | 1-24 hours |

---

## ?? Email Settings

```json
{
  "Email": {
    "Provider": "Smtp",
    "FromAddress": "noreply@workhub.com",
    "FromName": "WorkHub",
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "Username": "your-username",
      "Password": "your-password",
      "EnableSsl": true
    },
    "SendGrid": {
      "ApiKey": "your-sendgrid-api-key"
    },
    "TemplatesPath": "EmailTemplates"
  }
}
```

**SMTP Parameters:**

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Host` | SMTP server hostname | Required |
| `Port` | SMTP port | `587` |
| `Username` | SMTP username | - |
| `Password` | SMTP password | - |
| `EnableSsl` | Use TLS/SSL | `true` |

**Common SMTP Configurations:**

```json
// Gmail
"Smtp": {
  "Host": "smtp.gmail.com",
  "Port": 587,
  "Username": "your-email@gmail.com",
  "Password": "app-password",
  "EnableSsl": true
}

// Outlook/Office 365
"Smtp": {
  "Host": "smtp.office365.com",
  "Port": 587,
  "Username": "your-email@company.com",
  "Password": "your-password",
  "EnableSsl": true
}

// Amazon SES
"Smtp": {
  "Host": "email-smtp.us-east-1.amazonaws.com",
  "Port": 587,
  "Username": "your-ses-smtp-user",
  "Password": "your-ses-smtp-password",
  "EnableSsl": true
}
```

---

## ?? Logging (Serilog)

```json
{
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File"],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.Hosting.Lifetime": "Information",
        "Microsoft.EntityFrameworkCore": "Warning",
        "Microsoft.EntityFrameworkCore.Database.Command": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} | {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "File",
        "Args": {
          "path": "logs/workhub-.log",
          "rollingInterval": "Day",
          "retainedFileCountLimit": 30,
          "fileSizeLimitBytes": 10485760,
          "outputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {CorrelationId} | {SourceContext} | {Message:lj}{NewLine}{Exception}"
        }
      }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId", "WithCorrelationId"],
    "Properties": {
      "Application": "WorkHub.WebApi"
    }
  }
}
```

**Log Levels:**

| Level | Value | Usage |
|-------|-------|-------|
| `Verbose` | 0 | Detailed debugging |
| `Debug` | 1 | Development debugging |
| `Information` | 2 | Normal operations |
| `Warning` | 3 | Unusual situations |
| `Error` | 4 | Errors and exceptions |
| `Fatal` | 5 | Critical failures |

**Enable SQL Query Logging:**
```json
"Override": {
  "Microsoft.EntityFrameworkCore.Database.Command": "Information"
}
```

---

## ?? CORS Settings

```json
{
  "Cors": {
    "AllowedOrigins": [
      "https://workhub.example.com",
      "https://app.workhub.example.com"
    ],
    "AllowedMethods": ["GET", "POST", "PUT", "DELETE", "OPTIONS"],
    "AllowedHeaders": ["Content-Type", "Authorization", "X-Correlation-ID"],
    "ExposedHeaders": ["X-Total-Count", "X-Page-Number", "X-Page-Size"],
    "AllowCredentials": true,
    "MaxAge": 600
  }
}
```

**Parameters:**

| Parameter | Description | Default |
|-----------|-------------|---------|
| `AllowedOrigins` | Allowed request origins | Required |
| `AllowedMethods` | Allowed HTTP methods | All |
| `AllowedHeaders` | Allowed request headers | All |
| `ExposedHeaders` | Headers exposed to browser | None |
| `AllowCredentials` | Allow cookies/auth | `false` |
| `MaxAge` | Preflight cache (seconds) | `0` |

---

## ??? Kestrel Server

```json
{
  "Kestrel": {
    "Endpoints": {
      "Http": {
        "Url": "http://localhost:5000"
      },
      "Https": {
        "Url": "https://localhost:7117",
        "Certificate": {
          "Path": "certificate.pfx",
          "Password": "cert-password"
        }
      }
    },
    "Limits": {
      "MaxConcurrentConnections": 1000,
      "MaxConcurrentUpgradedConnections": 1000,
      "MaxRequestBodySize": 104857600,
      "KeepAliveTimeout": "00:02:00",
      "RequestHeadersTimeout": "00:00:30"
    }
  }
}
```

**Limit Parameters:**

| Parameter | Description | Default |
|-----------|-------------|---------|
| `MaxConcurrentConnections` | Max concurrent connections | Unlimited |
| `MaxConcurrentUpgradedConnections` | Max WebSocket connections | Unlimited |
| `MaxRequestBodySize` | Max request body (bytes) | 30 MB |
| `KeepAliveTimeout` | Keep-alive timeout | 2 minutes |
| `RequestHeadersTimeout` | Headers timeout | 30 seconds |

---

## ?? Environment Variables

Override any configuration using environment variables:

```bash
# Connection string
ConnectionStrings__DefaultConnection="Server=...;Database=..."

# JWT settings
Jwt__SecretKey="your-secret-key"
Jwt__AccessTokenExpirationMinutes=30

# Redis
Redis__ConnectionString="redis.example.com:6379"

# Logging
Serilog__MinimumLevel__Default="Debug"
```

**Pattern:** `Section__Key=Value` (double underscore)

**Docker Compose Example:**
```yaml
environment:
  - ConnectionStrings__DefaultConnection=Server=db;Database=WorkHub;...
  - Jwt__SecretKey=${JWT_SECRET}
  - Redis__ConnectionString=redis:6379
```

**Azure App Service:**
Configure in Application Settings as:
- Name: `ConnectionStrings__DefaultConnection`
- Value: `Server=...`

---

## ?? Complete Configuration Example

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=WorkHub;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-minimum-32-characters",
    "Issuer": "WorkHub",
    "Audience": "WorkHub.Users",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  },
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "WorkHub:",
    "DefaultExpirationMinutes": 30
  },
  "Outbox": {
    "ProcessingIntervalSeconds": 5,
    "BatchSize": 100,
    "MaxRetryAttempts": 5,
    "RetentionDays": 7
  },
  "Email": {
    "Provider": "Smtp",
    "FromAddress": "noreply@workhub.com",
    "FromName": "WorkHub",
    "Smtp": {
      "Host": "smtp.example.com",
      "Port": 587,
      "EnableSsl": true
    }
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information"
    },
    "WriteTo": [
      { "Name": "Console" }
    ]
  },
  "Kestrel": {
    "Limits": {
      "MaxRequestBodySize": 104857600
    }
  }
}
```

---

*Last Updated: 2025*

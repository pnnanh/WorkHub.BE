# Getting Started Guide

Welcome to the WorkHub Backend project! This guide will help you set up your development environment and understand the basics of the codebase.

---

## ?? Prerequisites

Before you begin, ensure you have the following installed:

| Tool | Version | Purpose |
|------|---------|---------|
| **.NET SDK** | 10.0 or later | Application runtime |
| **SQL Server** | 2019+ or LocalDB | Primary database |
| **Redis** | 6.0+ | **REQUIRED** - Caching, SSE, Presence, SignalR backplane |
| **Visual Studio 2022** | 17.8+ | Recommended IDE |
| **Git** | Latest | Version control |

### ?? Redis is Required (Not Optional)

Redis is **essential** for:
- ? **SSE Notifications** - Real-time notification streaming
- ? **User Presence** - Online/offline status tracking
- ? **SignalR Backplane** - Multi-instance support
- ? **Distributed Caching** - Performance optimization
- ? **Rate Limiting** - API throttling

**Installation Options:**

**Windows (Docker - Recommended):**
```bash
docker run -d --name workhub-redis -p 6379:6379 redis:latest
```

**Windows (Chocolatey):**
```bash
choco install redis-64
```

**Linux/macOS:**
```bash
# Ubuntu/Debian
sudo apt-get install redis-server

# macOS
brew install redis

# Start Redis
redis-server
```

**Verify Redis:**
```bash
redis-cli ping
# Should return: PONG
```

### Optional Tools
- **Redis** - Caching and real-time features (recommended but has in-memory fallback)
- **RabbitMQ** - Message queuing (optional, can be disabled in configuration)
- **Docker Desktop** - For containerized development
- **Azure Data Studio** - Database management
- **Postman/Insomnia** - API testing
- **GraphQL Playground Extension** - GraphQL testing (built-in at `/graphql`)

---

## ?? Quick Start

### 1. Clone the Repository

```bash
git clone https://github.com/pnnanh/WorkHub.git
cd WorkHub/WorkHub.BE
```

### 2. Open the Solution

Open `WorkHub.sln` in Visual Studio 2022 or use the command line:

```bash
dotnet restore
```

### 3. Configure Application Settings

Copy the sample configuration and update with your settings:

**`src/WebApi/appsettings.Development.json`**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=WorkHub;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-here-minimum-32-characters",
    "Issuer": "WorkHub",
    "Audience": "WorkHub.Users",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

### 4. Apply Database Migrations

Each module has its own database schema. Apply migrations for all modules:

```bash
# From solution root directory
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Users/Users.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Organization/Organization.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Teams/Teams.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Tasks/Tasks.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Calendar/Calendar.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Meetings/Meetings.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Chat/Chat.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Notifications/Notifications.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/FileStorage/FileStorage.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/AuditLog/AuditLog.Infrastructure --startup-project src/WebApi
```

### 5. Run the Application

#### Option A: Run WebApi only
```bash
dotnet run --project src/WebApi
```

#### Option B: Run with Background Worker (Recommended)
Run both projects simultaneously:

**Terminal 1 - WebApi:**
```bash
dotnet run --project src/WebApi
```

**Terminal 2 - Outbox Worker:**
```bash
dotnet run --project src/WorkHub.OutboxWorker
```

### 6. Verify the Setup

- **API Health Check:** `https://localhost:7117/health`
- **Swagger UI:** `https://localhost:7117/swagger`

---

## ?? Development Workflow

### Building the Solution

```bash
# Build all projects
dotnet build

# Build specific project
dotnet build src/WebApi/WebApi.csproj
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test tests/UnitTests
dotnet test tests/IntegrationTests
dotnet test tests/EndToEndTests
```

### Adding New Migrations

When you modify domain entities, create a new migration:

```bash
# Example for Tasks module
dotnet ef migrations add YourMigrationName \
    --project src/Modules/Tasks/Tasks.Infrastructure \
    --startup-project src/WebApi \
    --output-dir Migrations
```

---

## ?? Project Structure Overview

```
WorkHub.BE/
??? src/
?   ??? WebApi/                    # Main API host
?   ??? WorkHub.OutboxWorker/      # Background worker service
?   ??? BuildingBlocks/            # Shared infrastructure
?   ??? SharedKernel/              # Shared domain concepts
?   ??? Infrastructure/            # Cross-cutting concerns
?   ??? Modules/                   # Business modules
?       ??? Auth/
?       ??? Users/
?       ??? Organization/
?       ??? Teams/
?       ??? Tasks/
?       ??? Calendar/
?       ??? Meetings/
?       ??? Chat/
?       ??? Notifications/
?       ??? FileStorage/
?       ??? AuditLog/
??? tests/
?   ??? UnitTests/
?   ??? IntegrationTests/
?   ??? EndToEndTests/
??? docs/                          # Documentation
```

For detailed structure explanation, see [Project Structure](./PROJECT_STRUCTURE.md).

---

## ?? Authentication Flow

### 1. Register a New User

```http
POST /api/v1/auth/register
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123",
  "firstName": "John",
  "lastName": "Doe"
}
```

### 2. Verify Email (if configured)

```http
POST /api/v1/auth/verify-email
Content-Type: application/json

{
  "email": "user@example.com",
  "token": "verification-token-from-email"
}
```

### 3. Login

```http
POST /api/v1/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123"
}
```

**Response:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "refresh-token-string",
  "expiresAt": "2025-03-15T12:00:00Z"
}
```

### 4. Use Access Token for API Calls

```http
GET /api/v1/users/me
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

### 5. Refresh Token When Expired

```http
POST /api/v1/auth/refresh
Content-Type: application/json

{
  "refreshToken": "refresh-token-string"
}
```

---

## ??? Common Development Tasks

### Creating a New Feature

1. **Add Command/Query** in `Module.Application/Commands/` or `Module.Application/Queries/`
2. **Add Handler** in the same folder
3. **Add Validator** using FluentValidation
4. **Add Controller Endpoint** in `Module.API/Controllers/`
5. **Add Request DTO** in `Module.API/Requests/` if needed

See [Development Guide](./guides/DEVELOPMENT.md) for detailed patterns.

### Debugging Tips

1. **Enable detailed logging** in `appsettings.Development.json`:
   ```json
   {
     "Serilog": {
       "MinimumLevel": {
         "Default": "Debug"
       }
     }
   }
   ```

2. **Check Outbox messages** for failed event processing

3. **Use Swagger UI** for API testing

4. **Check Redis** for cached data issues

---

## ?? Next Steps

1. [Architecture Overview](./architecture/OVERVIEW.md) - Understand the system design
2. [Project Structure](./architecture/PROJECT_STRUCTURE.md) - Learn the codebase organization
3. [Development Guide](./guides/DEVELOPMENT.md) - Follow coding standards
4. [API Reference](./API_REFERENCE.md) - Explore available endpoints

---

## ?? Troubleshooting

### Common Issues

#### SQL Server Not Installed/Running

If you encounter "Cannot connect to SQL Server" errors:

**Option 1: Install SQL Server LocalDB (Recommended for Development)**

```powershell
# Check if LocalDB is installed
sqllocaldb info

# If not installed, download SQL Server Express with LocalDB
# URL: https://go.microsoft.com/fwlink/?linkid=866658

# Or install via Chocolatey
choco install sql-server-express

# Or via winget
winget install Microsoft.SQLServer.2022.Express

# Create and start LocalDB instance
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

**Option 2: Install Full SQL Server Express**

1. Download from: https://www.microsoft.com/en-us/sql-server/sql-server-downloads
2. Choose **SQL Server 2022 Express Edition**
3. During installation:
   - ? Install Database Engine Services
   - ? Use Windows Authentication (or set SQL Server authentication)
   - ? Remember the instance name (usually: `localhost` or `localhost\SQLEXPRESS`)

4. Update connection string:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=WorkHub;Integrated Security=true;TrustServerCertificate=True"
     }
   }
   ```

For detailed database troubleshooting, see [Troubleshooting Guide](./TROUBLESHOOTING.md).

#### Database Migration Errors

```bash
# Reset database (development only)
dotnet ef database drop --project src/WebApi

# Apply migrations again
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
# ... (repeat for all modules)
```

#### Redis Connection Errors
- Verify Redis is running:
  ```bash
  redis-cli ping
  # Should return: PONG
  ```
- Check Redis connection string in `appsettings.Development.json`
- Install Redis:
  - Windows: `choco install redis-64` or use Docker
  - Linux/Mac: `sudo apt-get install redis-server` or `brew install redis`

#### JWT Token Issues
- Ensure secret key is at least 32 characters
- Check token expiration settings
- Verify issuer and audience match between client and server

#### Swagger Not Loading
- Check if the application started successfully
- Verify you're using HTTPS (`https://localhost:7117/swagger`)
- Check browser console for errors

#### Outbox Worker Not Processing Events
- Ensure `WorkHub.OutboxWorker` is running
- Check `outbox.OutboxMessages` table for unprocessed messages
- Verify OutboxBackgroundService is registered and started

#### GraphQL Playground Not Loading
- Verify you're using HTTPS (`https://localhost:7117/graphql`)
- Check if GraphQL services are registered in `Program.cs`
- Clear browser cache and try again

#### SSE Connection Fails
- Ensure Redis is running (`redis-cli ping`)
- Check if user is authenticated (valid JWT token)
- Verify SSE middleware is registered
- Check browser console for errors

---

## ?? Testing GraphQL API

### 1. Access GraphQL Playground

Navigate to: `https://localhost:7117/graphql`

### 2. Authenticate

Login via REST, then add token to HTTP Headers in GraphQL Playground:
```json
{
  "Authorization": "Bearer YOUR_ACCESS_TOKEN"
}
```

### 3. Example Queries

**Get Current User:**
```graphql
query {
  getMe {
    id
    email
    firstName
    lastName
  }
}
```

**Create Task:**
```graphql
mutation {
  createTask(input: {
    title: "Test Task"
    priority: HIGH
    organizationId: "org-id"
  }) {
    success
    taskId
  }
}
```

**Subscribe to Updates:**
```graphql
subscription {
  onTaskUpdated(taskId: "task-id") {
    title
    status
  }
}
```

---

## ?? Testing Real-Time Features

### SSE Notifications

**Browser Console:**
```javascript
const es = new EventSource('https://localhost:7117/api/notifications/stream');
es.addEventListener('notification', e => console.log(JSON.parse(e.data)));
```

### User Presence

```http
GET /api/users/presence/{userId}
Authorization: Bearer YOUR_TOKEN
```

---

*Last Updated: February 2026 | Version 3.2.1*

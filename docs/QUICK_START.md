# Quick Start Guide

**?? Goal:** Get WorkHub running in 5 minutes!

**Version:** 3.2.1  
**Target:** Complete Beginners

---

## ? Prerequisites (One-Time Setup)

Before you start, install these tools:

| Tool | Download Link | Purpose |
|------|--------------|---------|
| **.NET 10 SDK** | [Download](https://dotnet.microsoft.com/download/dotnet/10.0) | Run the application |
| **SQL Server LocalDB** | [Download](https://go.microsoft.com/fwlink/?linkid=866658) | Database |
| **Git** | [Download](https://git-scm.com/downloads) | Clone repository |
| **Visual Studio Code** | [Download](https://code.visualstudio.com/) | Code editor (recommended) |

**Optional:**
- **Redis** (for caching) - Can skip for initial setup
- **Visual Studio 2022** (full IDE alternative to VS Code)

---

## ?? 5-Minute Setup

### Step 1: Clone the Repository (1 minute)

```bash
git clone https://github.com/pnnanh/WorkHub.git
cd WorkHub/WorkHub.BE
```

### Step 2: Verify SQL Server is Running (1 minute)

```bash
# Check if LocalDB is installed
sqllocaldb info

# If installed, start it
sqllocaldb start MSSQLLocalDB
```

**? If not installed:** Follow the [SQL Server Setup Guide](./guides/TROUBLESHOOTING.md#sql-server-setup)

### Step 3: Restore Packages (1 minute)

```bash
dotnet restore
```

### Step 4: Apply Database Migrations (1 minute)

**Option A: Quick Setup (All Modules)**
```bash
# Windows PowerShell
.\tools\apply-all-migrations.ps1

# Linux/Mac (if script exists)
./tools/apply-all-migrations.sh
```

**Option B: Manual Setup (First Module Only - Faster)**
```bash
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
```

### Step 5: Run the Application (1 minute)

```bash
# Run the API
dotnet run --project src/WebApi
```

**?? Success!** You should see:
```
Now listening on: https://localhost:7117
```

---

## ? Verify Setup

### Test 1: Health Check

Open in browser: `https://localhost:7117/health`

**Expected:** JSON response with `"status": "Healthy"`

### Test 2: Swagger UI

Open in browser: `https://localhost:7117/swagger`

**Expected:** Interactive API documentation

### Test 3: GraphQL Playground ? NEW

Open in browser: `https://localhost:7117/graphql`

**Expected:** GraphQL IDE (Banana Cake Pop)

### Test 4: Your First GraphQL Query ? NEW

1. Go to GraphQL Playground: `https://localhost:7117/graphql`
2. Login first to get token (use Swagger or curl)
3. Add token to HTTP Headers in GraphQL Playground:
   ```json
   {
     "Authorization": "Bearer YOUR_ACCESS_TOKEN"
   }
   ```
4. Run this query:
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

**Expected:** Your user profile in JSON format

---

## ?? Your First API Call

### Register a User

**Using Swagger:**
1. Go to `https://localhost:7117/swagger`
2. Find `POST /api/v1/auth/register`
3. Click "Try it out"
4. Enter:
   ```json
   {
     "email": "test@example.com",
     "password": "SecurePass123!",
     "firstName": "John",
     "lastName": "Doe"
   }
   ```
5. Click "Execute"

**Using curl:**
```bash
curl -X POST https://localhost:7117/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "SecurePass123!",
    "firstName": "John",
    "lastName": "Doe"
  }'
```

**Expected Response:**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### Login

```bash
curl -X POST https://localhost:7117/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "SecurePass123!"
  }'
```

**Expected Response:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "...",
  "expiresAt": "2026-02-09T12:00:00Z"
}
```

---

## ?? Quick GraphQL Test ? NEW

### Your First GraphQL Mutation

After you have an access token from login:

**In GraphQL Playground:**
```graphql
mutation {
  createTask(input: {
    title: "My First GraphQL Task"
    description: "Testing GraphQL API"
    priority: HIGH
    organizationId: "YOUR_ORG_ID"
  }) {
    success
    taskId
    errorMessage
  }
}
```

**Expected Response:**
```json
{
  "data": {
    "createTask": {
      "success": true,
      "taskId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "errorMessage": null
    }
  }
}
```

### GraphQL Subscription (Real-Time)

```graphql
subscription {
  onTaskUpdated(taskId: "YOUR_TASK_ID") {
    taskId
    title
    status
    updatedAt
  }
}
```

**What happens:** The subscription stays open and you'll receive updates whenever the task changes!

---

## ?? Quick SSE Test ? NEW

### Test Server-Sent Events

**Open Browser Console (F12):**
```javascript
// Connect to SSE stream
const eventSource = new EventSource('https://localhost:7117/api/notifications/stream');

// Listen for notifications
eventSource.addEventListener('notification', (event) => {
  const data = JSON.parse(event.data);
  console.log('?? Notification received:', data);
});

// Listen for heartbeat
eventSource.addEventListener('heartbeat', (event) => {
  console.log('?? Heartbeat:', event.data);
});

console.log('? SSE connection established!');
```

**Trigger a Test Notification:**

In another tab (using Swagger or curl):
```bash
curl -X POST https://localhost:7117/api/v1/notifications/send \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "YOUR_USER_ID",
    "type": "Info",
    "title": "Test SSE",
    "message": "Testing Server-Sent Events!"
  }'
```

**Expected:** You should see the notification appear in your browser console immediately! ??

---

## ?? Next Steps

**For Complete Beginners:**
- ?? [Developer Guide](./DEVELOPER_GUIDE.md) - Learn the basics
- ?? [Architecture Overview](./architecture/OVERVIEW.md) - Understand the system

**For Frontend Developers:**
- ?? [API Reference](./API_REFERENCE.md) - All endpoints
- ?? [GraphQL Guide](./reference/GRAPHQL.md) - GraphQL API

**For Backend Developers:**
- ?? [Development Guide](./guides/DEVELOPMENT.md) - Coding standards
- ??? [Project Structure](./architecture/PROJECT_STRUCTURE.md) - Code organization

---

## ? Common Issues

### "Cannot connect to SQL Server"

**Fix:**
```bash
# Start LocalDB
sqllocaldb start MSSQLLocalDB

# Or install SQL Server LocalDB if not installed
# Download: https://go.microsoft.com/fwlink/?linkid=866658
```

### "Port 7117 already in use"

**Fix:**
```bash
# Find and kill the process using port 7117
# Windows PowerShell:
Get-Process -Id (Get-NetTCPConnection -LocalPort 7117).OwningProcess | Stop-Process

# Or change the port in: src/WebApi/Properties/launchSettings.json
```

### "Migration failed"

**Fix:**
```bash
# Reset database (development only)
dotnet ef database drop --project src/WebApi --force

# Re-apply migrations
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
```

**More Help:** See [Troubleshooting Guide](./guides/TROUBLESHOOTING.md)

---

## ?? Congratulations!

You now have WorkHub running locally! 

**What you can do:**
- ? Browse API documentation (Swagger)
- ? Make API calls (register, login, create tasks)
- ? Query data (GraphQL)
- ? Start developing!

---

*Last Updated: February 2026 | Version 3.2.0*

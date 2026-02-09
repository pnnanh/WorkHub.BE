# Developer Guide

**Complete onboarding guide for developers joining the WorkHub Backend project**

> **?? New to the project?** Start here! This guide walks you through setup, architecture basics, and your first feature.
> 
> **?? Looking for coding standards?** See [Development Guidelines](./guides/DEVELOPMENT.md) for detailed coding standards and conventions.

**Version:** 3.2.1  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [Introduction](#introduction)
2. [Architecture Basics](#architecture-basics)
3. [Development Workflow](#development-workflow)
4. [Creating Your First Feature](#creating-your-first-feature)
5. [Testing](#testing)
6. [Common Tasks](#common-tasks)
7. [Best Practices](#best-practices)

---

## ?? Introduction

### What is WorkHub?

WorkHub is a comprehensive company management system built with:
- **.NET 10** - Modern C# backend
- **Modular Monolith** - 11 independent modules
- **Clean Architecture** - Separation of concerns
- **GraphQL + REST** - Flexible APIs

### Who is this guide for?

- ? Developers new to the project
- ? Junior developers learning Clean Architecture
- ? Anyone contributing to WorkHub

---

## ??? Architecture Basics

### High-Level Overview

```
???????????????????????????????????????????
?         Frontend (React/Mobile)          ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?    WebApi + GraphQL (Entry Point)       ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?   11 Business Modules (Independent)     ?
?  Auth ? Users ? Teams ? Tasks ? etc.    ?
???????????????????????????????????????????
             ?
             ?
???????????????????????????????????????????
?  BuildingBlocks + Infrastructure        ?
?  (Shared patterns & services)           ?
???????????????????????????????????????????
```

### Module Structure (Clean Architecture)

Each module has 4 layers:

```
Module.API/              ? Controllers (thin)
    ?
Module.Application/      ? Commands, Queries, Handlers
    ?
Module.Domain/           ? Business Logic, Entities
    ?
Module.Infrastructure/   ? Database, Repositories
```

**Key Rule:** Dependencies flow **inward** (API ? Application ? Domain ? Infrastructure)

### 11 Business Modules

| Module | Purpose | Complexity |
|--------|---------|------------|
| **Auth** | Authentication & JWT tokens | Medium |
| **Users** | User profiles & management | Medium |
| **Organization** | Multi-tenant organizations | High |
| **Teams** | Team management | High |
| **Tasks** | Task tracking & comments | Very High |
| **Calendar** | Events & scheduling | High |
| **Meetings** | Meeting management | High |
| **Chat** | Real-time messaging | High |
| **Notifications** | Push notifications | Medium |
| **FileStorage** | File uploads & storage | Low |
| **AuditLog** | Activity logging | Low |

---

## ?? Development Workflow

### Step 1: Get the Code

```bash
# Clone repository
git clone https://github.com/pnnanh/WorkHub.git
cd WorkHub/WorkHub.BE

# Restore packages
dotnet restore

# Apply migrations (first time only)
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
# ... repeat for other modules (see QUICK_START.md)
```

### Step 2: Run the Application

```bash
# Terminal 1: Run API
dotnet run --project src/WebApi

# Terminal 2: Run Background Worker (optional)
dotnet run --project src/WorkHub.OutboxWorker
```

### Step 3: Make Changes

```bash
# Create a new branch
git checkout -b feature/your-feature-name

# Make your changes
# ... edit code ...

# Build and test
dotnet build
dotnet test

# Commit
git add .
git commit -m "feat: add new feature"
git push origin feature/your-feature-name
```

---

## ??? Creating Your First Feature

Let's create a simple feature: **"Mark Task as Important"**

### Step 1: Add Domain Logic

**File:** `src/Modules/Tasks/Tasks.Domain/Aggregates/Task.cs`

```csharp
public void MarkAsImportant()
{
    if (Status == TaskStatus.Cancelled)
        throw new InvalidOperationException("Cannot mark cancelled task as important");
    
    IsImportant = true;
    UpdatedAt = DateTime.UtcNow;
    
    RaiseDomainEvent(new TaskMarkedAsImportantDomainEvent(Id));
}
```

### Step 2: Create Command

**File:** `src/Modules/Tasks/Tasks.Application/Commands/MarkTaskAsImportant/MarkTaskAsImportantCommand.cs`

```csharp
namespace Tasks.Application.Commands.MarkTaskAsImportant;

public sealed record MarkTaskAsImportantCommand(Guid TaskId) : ICommand<Result>;
```

### Step 3: Create Handler

**File:** `src/Modules/Tasks/Tasks.Application/Commands/MarkTaskAsImportant/MarkTaskAsImportantCommandHandler.cs`

```csharp
namespace Tasks.Application.Commands.MarkTaskAsImportant;

public sealed class MarkTaskAsImportantCommandHandler 
    : ICommandHandler<MarkTaskAsImportantCommand, Result>
{
    private readonly ITaskRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkTaskAsImportantCommandHandler(
        ITaskRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MarkTaskAsImportantCommand request, 
        CancellationToken ct)
    {
        var task = await _repository.GetByIdAsync(request.TaskId, ct);
        
        if (task is null)
            return Result.Failure(Error.NotFound("Task.NotFound", "Task not found"));

        task.MarkAsImportant();
        
        await _unitOfWork.SaveChangesAsync(ct);
        
        return Result.Success();
    }
}
```

### Step 4: Add Validator

**File:** `src/Modules/Tasks/Tasks.Application/Commands/MarkTaskAsImportant/MarkTaskAsImportantCommandValidator.cs`

```csharp
namespace Tasks.Application.Commands.MarkTaskAsImportant;

public sealed class MarkTaskAsImportantCommandValidator 
    : AbstractValidator<MarkTaskAsImportantCommand>
{
    public MarkTaskAsImportantCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");
    }
}
```

### Step 5: Add API Endpoint

**File:** `src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs`

```csharp
[HttpPost("{id}/mark-important")]
public async Task<IActionResult> MarkAsImportant(Guid id)
{
    var command = new MarkTaskAsImportantCommand(id);
    var result = await _sender.Send(command);
    
    return result.IsSuccess ? Ok() : BadRequest(result.Error);
}
```

### Step 6: Test Your Feature

```bash
# Build
dotnet build

# Run tests (if you wrote them)
dotnet test

# Run the application
dotnet run --project src/WebApi

# Test with curl
curl -X POST https://localhost:7117/api/v1/tasks/{taskId}/mark-important \
  -H "Authorization: Bearer YOUR_TOKEN"
```

---

## ?? Testing

### Unit Tests

```csharp
// tests/UnitTests/Tasks/MarkTaskAsImportantCommandHandlerTests.cs
public class MarkTaskAsImportantCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidTask_ShouldMarkAsImportant()
    {
        // Arrange
        var task = TaskEntity.Create(...);
        var repository = Substitute.For<ITaskRepository>();
        repository.GetByIdAsync(task.Id, default).Returns(task);
        
        var handler = new MarkTaskAsImportantCommandHandler(repository, unitOfWork);
        var command = new MarkTaskAsImportantCommand(task.Id);

        // Act
        var result = await handler.Handle(command, default);

        // Assert
        result.IsSuccess.Should().BeTrue();
        task.IsImportant.Should().BeTrue();
    }
}
```

### Run Tests

```bash
# Run all tests
dotnet test

# Run specific project tests
dotnet test tests/UnitTests

# Run with coverage
dotnet test /p:CollectCoverage=true
```

---

## ?? Common Tasks

### Adding a Database Migration

```bash
# Add migration
dotnet ef migrations add YourMigrationName \
    --project src/Modules/Tasks/Tasks.Infrastructure \
    --startup-project src/WebApi \
    --output-dir Migrations

# Apply migration
dotnet ef database update \
    --project src/Modules/Tasks/Tasks.Infrastructure \
    --startup-project src/WebApi
```

### Adding a New Module

See [Architecture Guide](./architecture/OVERVIEW.md#adding-a-new-module)

### Debugging

```bash
# Run in debug mode (Visual Studio)
F5

# Run with detailed logs
dotnet run --project src/WebApi --verbosity detailed

# Attach debugger to running process
# Visual Studio: Debug > Attach to Process
```

---

## ? Best Practices

### 1. Follow Clean Architecture

```csharp
// ? GOOD: Business logic in Domain
public class Task : AggregateRoot
{
    public void Complete()
    {
        if (Status == TaskStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete cancelled task");
        
        Status = TaskStatus.Done;
        RaiseDomainEvent(new TaskCompletedDomainEvent(Id));
    }
}

// ? BAD: Business logic in Controller
[HttpPost("{id}/complete")]
public async Task<IActionResult> Complete(Guid id)
{
    var task = await _repository.GetByIdAsync(id);
    task.Status = TaskStatus.Done; // Business logic in controller!
    await _repository.UpdateAsync(task);
    return Ok();
}
```

### 2. Use Result Pattern

```csharp
// ? GOOD: Return Result<T>
public async Task<Result<TaskDetailsDto>> Handle(GetTaskQuery request, CancellationToken ct)
{
    var task = await _repository.GetByIdAsync(request.TaskId, ct);
    
    if (task is null)
        return Result.Failure<TaskDetailsDto>(Error.NotFound("Task.NotFound", "Task not found"));
    
    return Result.Success(new TaskDetailsDto(...));
}

// ? BAD: Throw exceptions for expected errors
public async Task<TaskDetailsDto> Handle(GetTaskQuery request, CancellationToken ct)
{
    var task = await _repository.GetByIdAsync(request.TaskId, ct);
    
    if (task is null)
        throw new NotFoundException("Task not found"); // Bad!
    
    return new TaskDetailsDto(...);
}
```

### 3. Vertical Slice Organization

```
// ? GOOD: Grouped by feature
Tasks.Application/
??? Commands/
    ??? CreateTask/
    ?   ??? CreateTaskCommand.cs
    ?   ??? CreateTaskCommandHandler.cs
    ?   ??? CreateTaskCommandValidator.cs
    ??? CompleteTask/
        ??? CompleteTaskCommand.cs
        ??? CompleteTaskCommandHandler.cs
        ??? CompleteTaskCommandValidator.cs

// ? BAD: Grouped by type
Tasks.Application/
??? Commands/
?   ??? CreateTaskCommand.cs
?   ??? CompleteTaskCommand.cs
??? Handlers/
?   ??? CreateTaskCommandHandler.cs
?   ??? CompleteTaskCommandHandler.cs
??? Validators/
    ??? CreateTaskCommandValidator.cs
    ??? CompleteTaskCommandValidator.cs
```

### 4. Use Async/Await Properly

```csharp
// ? GOOD: Async all the way
public async Task<Result> Handle(CreateTaskCommand request, CancellationToken ct)
{
    var task = TaskEntity.Create(...);
    await _repository.AddAsync(task, ct);
    await _unitOfWork.SaveChangesAsync(ct);
    return Result.Success();
}

// ? BAD: Blocking on async
public Result Handle(CreateTaskCommand request)
{
    var task = TaskEntity.Create(...);
    _repository.AddAsync(task, default).Wait(); // Deadlock risk!
    _unitOfWork.SaveChangesAsync(default).Result;
    return Result.Success();
}
```

### 5. Domain Events for Cross-Module Communication

```csharp
// ? GOOD: Raise domain event
public void Complete()
{
    Status = TaskStatus.Done;
    CompletedAt = DateTime.UtcNow;
    
    RaiseDomainEvent(new TaskCompletedDomainEvent(Id, AssigneeId));
}

// In Notifications module:
public class TaskCompletedNotificationHandler : INotificationHandler<TaskCompletedDomainEvent>
{
    public async Task Handle(TaskCompletedDomainEvent notification, CancellationToken ct)
    {
        // Create notification for assignee
        var notif = Notification.Create(notification.AssigneeId, "Task completed", ...);
        await _repository.AddAsync(notif, ct);
    }
}

// ? BAD: Direct module dependency
public void Complete()
{
    Status = TaskStatus.Done;
    _notificationService.SendNotification(...); // Direct coupling!
}
```

---

## ?? Further Reading

**Essential:**
- [Quick Start](./QUICK_START.md) - 5-minute setup
- [API Reference](./API_REFERENCE.md) - All endpoints
- [Troubleshooting](./guides/TROUBLESHOOTING.md) - Common issues

**Advanced:**
- [Architecture Overview](./architecture/OVERVIEW.md) - Deep dive
- [Project Structure](./architecture/PROJECT_STRUCTURE.md) - Complete structure
- [Advanced Features](./reference/ADVANCED_FEATURES.md) - Outbox, caching, messaging

**For AI-Assisted Development:**
- [AI Coding Guide](./guides/AI_CODING.md) - AI code generation rules

---

## ?? Working with GraphQL

### GraphQL Playground

Access the interactive GraphQL IDE at:
```
https://localhost:7117/graphql
```

**Features:**
- ? Interactive schema explorer
- ?? Syntax highlighting & auto-completion
- ?? Query execution with real-time results
- ?? Built-in documentation
- ?? Authentication support

### Your First GraphQL Query

```graphql
query {
  getMe {
    id
    email
    firstName
    lastName
    avatar
  }
}
```

### Creating Data with Mutations

```graphql
mutation {
  createTask(input: {
    title: "Implement GraphQL API"
    priority: HIGH
    organizationId: "org-id"
  }) {
    success
    taskId
    errorMessage
  }
}
```

### Real-Time Updates with Subscriptions

```graphql
subscription {
  onTaskUpdated(taskId: "task-id") {
    taskId
    title
    status
    updatedAt
  }
}
```

### DataLoader Pattern (N+1 Prevention)

When querying related data, DataLoaders automatically batch requests:

```graphql
query {
  getTasks {
    items {
      title
      assignee {        # ? Batched via UsersDataLoader
        name
        email
      }
      team {           # ? Batched via TeamsDataLoader
        name
      }
    }
  }
}
```

**How it works:**
1. Load tasks (1 query)
2. GraphQL resolves assignee for 10 tasks
3. DataLoader batches them into 1 query
4. Same for teams

### GraphQL Best Practices

? **DO:**
- Use DataLoaders for related entities
- Keep mutations focused and atomic
- Use subscriptions for real-time updates
- Paginate large result sets

? **DON'T:**
- Expose domain entities (use DTOs)
- Bypass MediatR (use CQRS)
- Ignore authentication

---

## ?? Real-Time Features

### Server-Sent Events (SSE)

**Endpoint:** `GET /api/notifications/stream`

**Frontend:**
```javascript
const eventSource = new EventSource(
  '/api/notifications/stream'
);

eventSource.addEventListener('notification', (event) => {
  const notification = JSON.parse(event.data);
  console.log('New notification:', notification);
});

eventSource.addEventListener('heartbeat', (event) => {
  console.log('Connection alive:', event.data);
});
```

**When to Use:**
- ? Push notifications
- ? Real-time dashboard updates
- ? Live activity feeds
- ? Bi-directional chat (use SignalR)

### User Presence Tracking

**Check Online Status:**
```http
GET /api/users/presence/{userId}
Authorization: Bearer {token}

Response:
{
  "userId": "...",
  "isOnline": true,
  "connectionCount": 2
}
```

**GraphQL Subscription:**
```graphql
subscription {
  onUserPresenceChanged {
    userId
    isOnline
    lastSeen
  }
}
```

### Redis Setup

```json
{
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "Realtime": {
    "NotificationStream": {
      "HeartbeatIntervalSeconds": 30
    },
    "Presence": {
      "ConnectionTtlMinutes": 5
    }
  }
}
```

**Docker:**
```bash
docker run -d --name workhub-redis -p 6379:6379 redis:latest
```

---

*Last Updated: February 2026 | Version 3.2.1*

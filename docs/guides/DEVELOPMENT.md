# Development Guidelines

This document outlines coding standards, best practices, and development patterns used in the WorkHub Backend project.

---

## ?? Table of Contents

1. [Code Style & Conventions](#code-style--conventions)
2. [CQRS Pattern Implementation](#cqrs-pattern-implementation)
3. [Domain-Driven Design Guidelines](#domain-driven-design-guidelines)
4. [API Development](#api-development)
5. [Error Handling](#error-handling)
6. [Testing Guidelines](#testing-guidelines)
7. [Git Workflow](#git-workflow)

---

## ?? Code Style & Conventions

### General Rules

1. **Use C# 12+ features** where appropriate (primary constructors, collection expressions, etc.)
2. **Follow Microsoft naming conventions**
3. **Keep methods small** - single responsibility
4. **Avoid magic strings/numbers** - use constants or enums
5. **Use meaningful names** - self-documenting code over comments

### Naming Conventions

| Element | Convention | Example |
|---------|------------|---------|
| Classes | PascalCase | `TaskEntity`, `CreateTaskCommand` |
| Interfaces | I + PascalCase | `ITaskRepository`, `ICacheService` |
| Methods | PascalCase | `GetTaskAsync`, `CreateTask` |
| Properties | PascalCase | `Title`, `CreatedAt` |
| Private fields | _camelCase | `_repository`, `_logger` |
| Parameters | camelCase | `taskId`, `cancellationToken` |
| Constants | PascalCase | `MaxRetryAttempts` |
| Local variables | camelCase | `result`, `errorMessage` |

### File Naming

| Type | Pattern | Example |
|------|---------|---------|
| Command | `{Action}{Entity}Command.cs` | `CreateTaskCommand.cs` |
| Command Handler | `{Action}{Entity}CommandHandler.cs` | `CreateTaskCommandHandler.cs` |
| Validator | `{Action}{Entity}CommandValidator.cs` | `CreateTaskCommandValidator.cs` |
| Query | `{GetOrList}{Entity}Query.cs` | `GetTaskDetailsQuery.cs` |
| Query Handler | `{Query}Handler.cs` | `GetTaskDetailsQueryHandler.cs` |
| DTO | `{Entity}Dto.cs` | `TaskDetailsDto.cs` |
| Domain Event | `{Entity}{Action}DomainEvent.cs` | `TaskCreatedDomainEvent.cs` |
| Request | `{Action}{Entity}Request.cs` | `CreateTaskRequest.cs` |

### Class Structure Order

```csharp
public sealed class ExampleClass
{
    // 1. Constants
    private const int MaxItems = 100;

    // 2. Static fields
    private static readonly JsonSerializerOptions JsonOptions = new();

    // 3. Instance fields (readonly first)
    private readonly IRepository _repository;
    private readonly ILogger<ExampleClass> _logger;

    // 4. Constructors
    public ExampleClass(IRepository repository, ILogger<ExampleClass> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // 5. Properties
    public string Name { get; private set; }

    // 6. Public methods
    public async Task<Result> DoSomethingAsync(CancellationToken ct)
    {
        // ...
    }

    // 7. Private methods
    private void HelperMethod()
    {
        // ...
    }
}
```

### Async/Await Guidelines

```csharp
// ? DO: Use Async suffix for async methods
public async Task<Result> CreateTaskAsync(CreateTaskCommand command, CancellationToken ct)

// ? DO: Always pass CancellationToken
await _repository.AddAsync(entity, cancellationToken);

// ? DO: Use ConfigureAwait(false) in library code
await _httpClient.GetAsync(url, ct).ConfigureAwait(false);

// ? DON'T: Block on async code
var result = GetTaskAsync().Result; // Deadlock risk!

// ? DON'T: Use async void (except event handlers)
public async void BadMethod() // Wrong!
```

---

## ?? CQRS Pattern Implementation

### Creating a Command

**Step 1: Define the Command**

```csharp
// Location: Module.Application/Commands/{UseCase}/{UseCase}Command.cs
namespace Tasks.Application.Commands.CreateTask;

public sealed record CreateTaskCommand(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate
) : ICommand<Result<Guid>>;
```

**Step 2: Create the Handler**

```csharp
// Location: Module.Application/Commands/{UseCase}/{UseCase}CommandHandler.cs
namespace Tasks.Application.Commands.CreateTask;

public sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public CreateTaskCommandHandler(
        ITaskRepository repository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken ct)
    {
        // 1. Create domain entity (business rules enforced here)
        var taskResult = TaskEntity.Create(
            request.OrganizationId,
            request.TeamId,
            request.Title,
            request.Description,
            request.Priority,
            request.DueDate,
            _currentUser.UserId);

        if (taskResult.IsFailure)
            return Result.Failure<Guid>(taskResult.Error);

        // 2. Persist via repository
        await _repository.AddAsync(taskResult.Value, ct);
        
        // 3. Commit transaction (domain events are captured by OutboxInterceptor)
        await _unitOfWork.SaveChangesAsync(ct);

        // 4. Return success with created ID
        return Result.Success(taskResult.Value.Id);
    }
}
```

**Step 3: Add Validation**

```csharp
// Location: Module.Application/Commands/{UseCase}/{UseCase}CommandValidator.cs
namespace Tasks.Application.Commands.CreateTask;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty()
            .WithMessage("Organization is required");

        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Title is required")
            .MaximumLength(200)
            .WithMessage("Title cannot exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(5000)
            .WithMessage("Description cannot exceed 5000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.DueDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Due date must be in the future")
            .When(x => x.DueDate.HasValue);

        RuleFor(x => x.Priority)
            .IsInEnum()
            .WithMessage("Invalid priority value");
    }
}
```

### Creating a Query

**Step 1: Define the Query and DTO**

```csharp
// Query
namespace Tasks.Application.Queries.GetTaskDetails;

public sealed record GetTaskDetailsQuery(Guid TaskId) : IQuery<Result<TaskDetailsDto>>;

// DTO
public sealed record TaskDetailsDto(
    Guid Id,
    string Title,
    string? Description,
    TaskStatus Status,
    TaskPriority Priority,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    DateTime CreatedAt,
    List<ChecklistItemDto> ChecklistItems,
    int CommentCount
);
```

**Step 2: Create the Handler**

```csharp
namespace Tasks.Application.Queries.GetTaskDetails;

public sealed class GetTaskDetailsQueryHandler : IQueryHandler<GetTaskDetailsQuery, Result<TaskDetailsDto>>
{
    private readonly ITaskReadStore _readStore;

    public GetTaskDetailsQueryHandler(ITaskReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<TaskDetailsDto>> Handle(GetTaskDetailsQuery request, CancellationToken ct)
    {
        var task = await _readStore.GetByIdAsync(request.TaskId, ct);
        
        if (task is null)
            return Result.Failure<TaskDetailsDto>(
                Error.NotFound("Task.NotFound", $"Task with ID {request.TaskId} not found"));

        return Result.Success(task);
    }
}
```

---

## ??? Domain-Driven Design Guidelines

### Aggregate Root Pattern

```csharp
public sealed class TaskEntity : AggregateRoot<Guid>
{
    // Private constructor for EF Core
    private TaskEntity() { }

    // Factory method enforces business rules
    public static Result<TaskEntity> Create(
        Guid organizationId,
        Guid? teamId,
        string title,
        string? description,
        TaskPriority priority,
        DateTime? dueDate,
        Guid creatorId)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure<TaskEntity>(Error.Validation("Task.TitleRequired", "Title is required"));

        if (dueDate.HasValue && dueDate.Value < DateTime.UtcNow)
            return Result.Failure<TaskEntity>(Error.Validation("Task.InvalidDueDate", "Due date must be in the future"));

        var task = new TaskEntity
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            TeamId = teamId,
            Title = title,
            Description = description,
            Status = TaskStatus.Todo,
            Priority = priority,
            DueDate = dueDate,
            CreatorId = creatorId,
            AssigneeId = creatorId,
            CreatedAt = DateTime.UtcNow
        };

        // Raise domain event
        task.RaiseDomainEvent(new TaskCreatedDomainEvent(task.Id, title, creatorId));

        return Result.Success(task);
    }

    // Business methods
    public Result Complete()
    {
        if (Status == TaskStatus.Cancelled)
            return Result.Failure(Error.Validation("Task.CannotComplete", "Cannot complete a cancelled task"));

        Status = TaskStatus.Done;
        CompletedAt = DateTime.UtcNow;

        RaiseDomainEvent(new TaskCompletedDomainEvent(Id, AssigneeId));

        return Result.Success();
    }

    public Result AssignTo(Guid assigneeId)
    {
        if (Status == TaskStatus.Done || Status == TaskStatus.Cancelled)
            return Result.Failure(Error.Validation("Task.CannotAssign", "Cannot assign a completed or cancelled task"));

        var previousAssignee = AssigneeId;
        AssigneeId = assigneeId;

        RaiseDomainEvent(new TaskAssignedDomainEvent(Id, assigneeId, previousAssignee));

        return Result.Success();
    }
}
```

### Domain Events

```csharp
// Location: Module.Domain/Events/{EntityAction}DomainEvent.cs
namespace Tasks.Domain.Events;

public sealed record TaskCreatedDomainEvent(
    Guid TaskId,
    string Title,
    Guid CreatorId
) : DomainEvent;

public sealed record TaskAssignedDomainEvent(
    Guid TaskId,
    Guid AssigneeId,
    Guid? PreviousAssigneeId
) : DomainEvent;
```

### Value Objects

```csharp
// Location: Module.Domain/ValueObjects/{Name}.cs or SharedKernel/Domain/ValueObjects/
public sealed class Email : ValueObject
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result.Failure<Email>(Error.Validation("Email.Required", "Email is required"));

        if (!IsValidEmailFormat(email))
            return Result.Failure<Email>(Error.Validation("Email.InvalidFormat", "Invalid email format"));

        return Result.Success(new Email(email.ToLowerInvariant()));
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    private static bool IsValidEmailFormat(string email)
        => Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
}
```

---

## ?? API Development

### Controller Pattern

```csharp
[ApiController]
[Route("api/v1/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly ISender _sender;

    public TasksController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Create a new task
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Permissions.TaskCreate)]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTask(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateTaskCommand(
            request.OrganizationId,
            request.TeamId,
            request.Title,
            request.Description,
            request.Priority,
            request.DueDate);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTaskDetails), new { id = result.Value }, result.Value)
            : HandleError(result.Error);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetTaskDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : HandleError(result.Error);
    }

    private IActionResult HandleError(Error error)
    {
        return error.Type switch
        {
            ErrorType.NotFound => NotFound(new { error = error.Code, message = error.Message }),
            ErrorType.Validation => BadRequest(new { error = error.Code, message = error.Message }),
            ErrorType.Conflict => Conflict(new { error = error.Code, message = error.Message }),
            ErrorType.Unauthorized => Unauthorized(new { error = error.Code, message = error.Message }),
            ErrorType.Forbidden => Forbid(),
            _ => StatusCode(500, new { error = error.Code, message = error.Message })
        };
    }
}
```

### Request DTOs

```csharp
// Location: Module.API/Requests/{Action}{Entity}Request.cs
namespace Tasks.API.Requests;

public sealed record CreateTaskRequest(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate
);

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate
);
```

---

## ?? Error Handling

### Using the Result Pattern

```csharp
// ? DO: Return Result for expected failures
public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken ct)
{
    var user = await _userRepository.GetByIdAsync(request.AssigneeId, ct);
    if (user is null)
        return Result.Failure<Guid>(Error.NotFound("User.NotFound", "Assignee not found"));

    // Business logic...
    return Result.Success(task.Id);
}

// ? DO: Chain results
public Result<TaskEntity> UpdateAndValidate(UpdateTaskRequest request)
{
    return ValidateTitle(request.Title)
        .Bind(() => ValidateDueDate(request.DueDate))
        .Bind(() => ApplyChanges(request));
}

// ? DON'T: Throw exceptions for expected failures
if (user is null)
    throw new NotFoundException("User not found"); // Wrong!
```

### Error Codes Convention

```csharp
// Pattern: {Module}.{ErrorType}
Error.NotFound("Task.NotFound", "Task not found");
Error.Validation("Task.InvalidStatus", "Invalid status transition");
Error.Conflict("Task.AlreadyCompleted", "Task is already completed");
Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password");
```

---

## ?? Testing Guidelines

### Unit Test Structure

```csharp
public class CreateTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly CreateTaskCommandHandler _handler;

    public CreateTaskCommandHandlerTests()
    {
        _repositoryMock = new Mock<ITaskRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new CreateTaskCommandHandler(_repositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsSuccessWithTaskId()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "Test Task",
            Description: "Description",
            Priority: TaskPriority.Medium,
            DueDate: DateTime.UtcNow.AddDays(7));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Handle_EmptyTitle_ReturnsValidationError(string? title)
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: title!,
            Description: null,
            Priority: TaskPriority.Low,
            DueDate: null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }
}
```

### Test Naming Convention

```
{MethodName}_{Scenario}_{ExpectedBehavior}
```

Examples:
- `Handle_ValidCommand_ReturnsSuccessWithTaskId`
- `Handle_EmptyTitle_ReturnsValidationError`
- `Complete_AlreadyCancelled_ReturnsError`

---

## ?? Git Workflow

### Branch Naming

| Type | Pattern | Example |
|------|---------|---------|
| Feature | `feature/{ticket-id}-{short-description}` | `feature/WH-123-add-task-reminders` |
| Bugfix | `bugfix/{ticket-id}-{short-description}` | `bugfix/WH-456-fix-task-assignment` |
| Hotfix | `hotfix/{ticket-id}-{short-description}` | `hotfix/WH-789-security-fix` |
| Release | `release/{version}` | `release/1.2.0` |

### Commit Messages

Follow conventional commits:

```
type(scope): subject

body (optional)

footer (optional)
```

Types:
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation
- `refactor`: Code refactoring
- `test`: Adding tests
- `chore`: Maintenance tasks

Examples:
```
feat(tasks): add reminder functionality

- Add SetReminderCommand and handler
- Add ReminderBackgroundService
- Update TaskEntity with ReminderAt property

Closes #123
```

```
fix(auth): handle expired refresh tokens correctly

Previously, expired tokens returned 500 error. Now returns 401 with
proper error message.

Fixes #456
```

### Pull Request Checklist

- [ ] Code follows project conventions
- [ ] Unit tests added/updated
- [ ] Integration tests added/updated (if applicable)
- [ ] Documentation updated
- [ ] No build warnings
- [ ] PR description explains changes
- [ ] Related issue linked

---

## ?? GraphQL Development Guidelines

### GraphQL Type Definitions

GraphQL types MUST use DTOs from Application layer, never domain entities:

```csharp
// ? GOOD: Use DTO
public class TaskType : ObjectType<TaskListItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<TaskListItemDto> descriptor)
    {
        descriptor.Description("Represents a task in the system");
        
        descriptor
            .Field(t => t.Id)
            .Type<NonNullType<IdType>>();
            
        descriptor
            .Field(t => t.Title)
            .Type<NonNullType<StringType>>();
            
        // Resolve related entities via DataLoader
        descriptor
            .Field("assignee")
            .ResolveWith<TaskResolvers>(r => r.GetAssignee(default!, default!, default!))
            .Description("The user assigned to this task");
    }
}

// ? BAD: Use domain entity
public class TaskType : ObjectType<TaskEntity> // Never expose domain entities!
```

### DataLoader Implementation

Always use DataLoaders to prevent N+1 queries:

```csharp
public class UsersDataLoader : BatchDataLoader<Guid, UserProfileDto>
{
    private readonly IMediator _mediator;

    public UsersDataLoader(
        IMediator mediator,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options)
    {
        _mediator = mediator;
    }

    protected override async Task<IReadOnlyDictionary<Guid, UserProfileDto>> LoadBatchAsync(
        IReadOnlyList<Guid> keys,
        CancellationToken cancellationToken)
    {
        // Single query to load all requested users
        var query = new GetUsersByIdsQuery(keys.ToList());
        var users = await _mediator.Send(query, cancellationToken);
        
        return users.ToDictionary(u => u.Id, u => u);
    }
}
```

**Best Practices:**
- ? One DataLoader per entity type
- ? Always use MediatR queries inside DataLoaders
- ? Return dictionary for O(1) lookups
- ? Register DataLoaders in DI container

### GraphQL Mutations

Mutations should delegate to MediatR commands:

```csharp
[ExtendObjectType("Mutation")]
public class TaskMutations
{
    public async Task<TaskMutationResult> CreateTask(
        CreateTaskInput input,
        [Service] IMediator mediator,
        CancellationToken ct)
    {
        var command = new CreateTaskCommand(
            input.Title,
            input.Description,
            input.Priority,
            input.OrganizationId);

        var result = await mediator.Send(command, ct);

        return new TaskMutationResult
        {
            Success = result.IsSuccess,
            TaskId = result.Value,
            ErrorMessage = result.IsFailure ? result.Error.Message : null
        };
    }
}
```

### GraphQL Subscriptions

Use pub/sub for real-time updates:

```csharp
[ExtendObjectType("Subscription")]
public class TaskSubscriptions
{
    [Subscribe]
    [Topic("task_updated_{taskId}")]
    public TaskUpdatedEvent OnTaskUpdated(
        [EventMessage] TaskUpdatedEvent message,
        Guid taskId)
    {
        return message;
    }
}

// Publish from domain event handler
public class TaskUpdatedDomainEventHandler : INotificationHandler<TaskUpdatedDomainEvent>
{
    private readonly ITopicEventSender _eventSender;

    public async Task Handle(TaskUpdatedDomainEvent notification, CancellationToken ct)
    {
        await _eventSender.SendAsync(
            $"task_updated_{notification.TaskId}",
            new TaskUpdatedEvent
            {
                TaskId = notification.TaskId,
                Title = notification.Title,
                Status = notification.Status,
                UpdatedAt = DateTime.UtcNow
            },
            ct);
    }
}
```

---

## ?? SSE Implementation Guidelines

### SSE Controller Pattern

```csharp
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationStreamController : ControllerBase
{
    private readonly INotificationPushService _pushService;
    private readonly ICurrentUserService _currentUser;

    [HttpGet("stream")]
    public async Task StreamNotifications(CancellationToken ct)
    {
        // Configure SSE headers
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["Connection"] = "keep-alive";
        Response.Headers["X-Accel-Buffering"] = "no"; // Disable nginx buffering

        var userId = _currentUser.UserId;
        var channel = Channel.CreateUnbounded<NotificationData>();

        // Subscribe to Redis Pub/Sub
        await _pushService.SubscribeAsync(userId, channel.Writer, ct);

        try
        {
            // Send heartbeat every 30 seconds
            using var heartbeatTimer = new PeriodicTimer(TimeSpan.FromSeconds(30));

            await foreach (var notification in channel.Reader.ReadAllAsync(ct))
            {
                // Send notification
                await Response.WriteAsync($"event: notification\n", ct);
                await Response.WriteAsync($"data: {JsonSerializer.Serialize(notification)}\n\n", ct);
                await Response.Body.FlushAsync(ct);

                // Send heartbeat if needed
                if (heartbeatTimer.TryTick())
                {
                    await Response.WriteAsync($"event: heartbeat\n", ct);
                    await Response.WriteAsync($"data: {DateTime.UtcNow:O}\n\n", ct);
                    await Response.Body.FlushAsync(ct);
                }
            }
        }
        finally
        {
            await _pushService.UnsubscribeAsync(userId, ct);
        }
    }
}
```

**Best Practices:**
- ? Use `Channel<T>` for backpressure handling
- ? Send heartbeat events (30s intervals)
- ? Clean up subscriptions in `finally` block
- ? Use `FlushAsync` after each write
- ? Respect `CancellationToken`

### Redis Pub/Sub Service

```csharp
public class RedisNotificationPushService : INotificationPushService
{
    private readonly IConnectionMultiplexer _redis;

    public async Task SubscribeAsync(
        Guid userId,
        ChannelWriter<NotificationData> writer,
        CancellationToken ct)
    {
        var subscriber = _redis.GetSubscriber();
        var channel = $"notification:{userId}";

        await subscriber.SubscribeAsync(channel, async (_, message) =>
        {
            var notification = JsonSerializer.Deserialize<NotificationData>(message!);
            if (notification != null)
            {
                await writer.WriteAsync(notification, ct);
            }
        });
    }

    public async Task PublishAsync(Guid userId, NotificationData notification, CancellationToken ct)
    {
        var subscriber = _redis.GetSubscriber();
        var channel = $"notification:{userId}";
        var message = JsonSerializer.Serialize(notification);

        await subscriber.PublishAsync(channel, message);
    }
}
```

---

## ?? User Presence Implementation

### Connection Tracking Service

```csharp
public class RedisConnectionTracker : IConnectionTracker
{
    private readonly IConnectionMultiplexer _redis;
    private readonly TimeSpan _connectionTtl = TimeSpan.FromMinutes(5);

    public async Task TrackConnectionAsync(Guid userId, string connectionId, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = $"user:{userId}:connections";

        // Add connection to set with TTL
        await db.SetAddAsync(key, connectionId);
        await db.KeyExpireAsync(key, _connectionTtl);
    }

    public async Task RemoveConnectionAsync(Guid userId, string connectionId, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = $"user:{userId}:connections";

        await db.SetRemoveAsync(key, connectionId);
    }

    public async Task<bool> IsUserOnlineAsync(Guid userId, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = $"user:{userId}:connections";

        var count = await db.SetLengthAsync(key);
        return count > 0;
    }

    public async Task<long> GetConnectionCountAsync(Guid userId, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var key = $"user:{userId}:connections";

        return await db.SetLengthAsync(key);
    }
}
```

**Best Practices:**
- ? Use Redis Sets for connection tracking
- ? Set TTL on connection keys (5 minutes)
- ? Clean up connections on disconnect
- ? Publish presence changes to subscribers

---

*Last Updated: February 2026 | Version 3.2.1*

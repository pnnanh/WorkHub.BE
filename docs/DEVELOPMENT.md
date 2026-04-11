# Development Guide

## 1. Local Setup

### Prerequisites

| Tool | Version | Purpose |
| ------ | --------- | --------- |
| .NET SDK | 10.0+ | Build and run |
| SQL Server | 2022+ | Primary database |
| Redis | 7+ | Cache, rate limiting, pub/sub |
| RabbitMQ | 3+ | Integration events (optional for dev) |
| Docker Desktop | Latest | Infrastructure services |
| IDE | VS 2022 / Rider / VS Code | Development |

### Infrastructure via Docker

```bash
docker compose up -d
```

| Service | Port | Credentials |
| --------- | ------ | ------------- |
| SQL Server | 1433 | sa / YourPassword |
| Redis | 6379 | (see compose file) |
| RabbitMQ | 5672 / 15672 | guest / guest |
| Elasticsearch | 9200 / 9300 | - |
| Redis Commander | 8081 | - |
| Adminer | 8080 | - |

### Database Setup

```powershell
# Apply all module migrations
.\tools\apply-all-migrations.ps1

# Or manually per module
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Users/Users.Infrastructure --startup-project src/WebApi
# ... repeat for all modules
```

### Add New Migration

```powershell
.\tools\add-migration.ps1 -Module <ModuleName> -Name <MigrationName>
```

### Run

```bash
dotnet run --project src/WebApi
dotnet run --project src/WorkHub.OutboxWorker  # separate terminal
```

---

## 2. Coding Standards

### Naming Conventions

| Element | Convention | Example |
| --------- | ----------- | --------- |
| Classes | PascalCase | `TaskAggregate` |
| Interfaces | IPascalCase | `ITaskRepository` |
| Private fields | _camelCase | `_taskRepository` |
| Parameters/locals | camelCase | `taskId` |
| Constants | PascalCase | `MaxRetryCount` |
| Enums | PascalCase | `TaskStatus.InProgress` |

### Code Organization

- Prefer small, focused methods.
- Avoid magic values — use constants and enums.
- Keep changes minimal and focused.
- Reuse existing abstractions from `BuildingBlocks` and `SharedKernel`.
- Never introduce alternative base abstractions when existing ones already exist.

---

## 3. CQRS Implementation Patterns

### Command Handler Pattern

```csharp
internal sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ITasksUnitOfWork _unitOfWork;

    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken ct)
    {
        // 1. Validate business rules
        var taskResult = TaskAggregate.Create(request.Title, request.Priority, ...);
        if (taskResult.IsFailure) return Result<Guid>.Failure(taskResult.Error);

        // 2. Persist
        await _taskRepository.AddAsync(taskResult.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct); // Triggers OutboxInterceptor

        // 3. Return
        return Result<Guid>.Success(taskResult.Value.Id.Value);
    }
}
```

### Query Handler Pattern

```csharp
internal sealed class GetCurrentUserQueryHandler : IQueryHandler<GetCurrentUserQuery, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(GetCurrentUserQuery query, CancellationToken ct)
    {
        var user = await _repository.GetByIdAsync(new UserId(query.UserId), ct);
        if (user is null) return Result<UserProfileDto>.Failure(Error.NotFound("User.NotFound", "User not found"));

        return Result<UserProfileDto>.Success(new UserProfileDto(...));
    }
}
```

### Validator Pattern (FluentValidation)

```csharp
public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.DueDate).GreaterThan(DateTime.UtcNow).When(x => x.DueDate.HasValue);
    }
}
```

### Controller Pattern

```csharp
[ApiController]
[Route("api/v1/tasks")]
public class TasksController : ControllerBase
{
    private readonly IRequestSender _sender;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        var command = new CreateTaskCommand(request.Title, request.Priority, ...);
        var result = await _sender.Send(command, ct);
        return result.ToActionResult(value => CreatedAtAction(nameof(GetById), new { id = value }, value));
    }
}
```

### Domain Event Handler Pattern

```csharp
internal sealed class TaskAssignedHandler : IDomainEventHandler<TaskAssignedDomainEvent>
{
    public async Task Handle(TaskAssignedDomainEvent notification, CancellationToken ct)
    {
        // Must be idempotent (may be retried)
        await _sender.Send(new SendNotificationCommand(
            notification.AssigneedToId, "Task Assigned", ...
        ), ct);
    }
}
```

---

## 4. Domain Modeling Rules

- Aggregates enforce invariants via methods: `task.Assign(userId)` not `task.AssigneeId = userId`.
- Avoid public setters on domain entities.
- State changes raise domain events: `RaiseDomainEvent(new TaskAssignedDomainEvent(...))`.
- Value objects validate on creation and return `Result<T>`.
- Repositories operate on **aggregate roots only** — never child entities.

---

## 5. Vertical Slice Structure

Each use case is a self-contained folder:

```text
<Module>.Application/
├── Commands/
│   ├── CreateTask/
│   │   ├── CreateTaskCommand.cs
│   │   ├── CreateTaskCommandHandler.cs
│   │   └── CreateTaskCommandValidator.cs
│   └── AssignTask/
│       ├── AssignTaskCommand.cs
│       └── AssignTaskCommandHandler.cs
├── Queries/
│   ├── GetTaskDetails/
│   │   ├── GetTaskDetailsQuery.cs
│   │   └── GetTaskDetailsQueryHandler.cs
│   └── ListTasks/
│       ├── ListTasksQuery.cs
│       └── ListTasksQueryHandler.cs
└── ReadStores/
    ├── TaskDetailsDto.cs
    └── TaskListItemDto.cs
```

---

## 6. Module Registration

Each module has a `<Module>Module.cs` in the API project:

```csharp
public static class TasksModule
{
    public static IServiceCollection AddTasksModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddModuleDbContext<TasksDbContext, ITasksUnitOfWork>(config, "tasks");
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ITasksReadStore, TasksReadStore>();
        services.AddModuleCqrs<TasksApplicationMarker>();
        return services;
    }
}
```

All modules are registered in `WebApi/Extensions/ModuleExtensions.AddAllModules()`.

---

## 7. Testing

### Test Pyramid

| Level | Target | Location |
| ------- | -------- | ---------- |
| Unit (70%) | Domain invariants, handlers, validators | `tests/UnitTests/` |
| Integration (20%) | DbContext, repositories, API endpoints | `tests/IntegrationTests/` |
| E2E (10%) | Critical user journeys | `tests/EndToEndTests/` |

### Naming Convention

```text
Method_Scenario_ExpectedResult
```

Examples: `Create_WithValidData_ReturnsSuccess`, `Complete_WhenCancelled_ReturnsFailure`

### Running Tests

```bash
dotnet test                                            # All tests
dotnet test tests/UnitTests/UnitTests.csproj           # Unit only
dotnet test --filter "FullyQualifiedName~Tasks"        # Filtered
```

### Test Guidelines

- Prefer builders/factories over inline setup.
- Keep fixtures deterministic.
- Isolate database state per test class/suite.
- New features should include relevant tests before merge.

---

## 8. Contributing

### Branch Strategy

- `main` — production-ready
- `develop` — integration branch
- `feature/<name>` — feature branches
- `fix/<name>` — bug fixes

### Commit Convention (Conventional Commits)

```text
type(scope): subject
```

Types: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`

Examples:

```text
feat(tasks): add checklist item management
fix(auth): correct token validation logic
refactor(chat): extract message validation
```

### PR Process

1. Create feature branch from `develop`.
2. Implement with tests.
3. Ensure `dotnet build` and `dotnet test` pass.
4. Open PR with description and linked issue.
5. Address review feedback.
6. Squash-merge into `develop`.

---

## 9. Troubleshooting

### Build Errors

| Error | Solution |
| ------- | ---------- |
| `CS0246: type or namespace not found` | `dotnet restore` then check project references |
| `CS0104: ambiguous reference` (e.g., TaskStatus) | Add alias: `using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;` |
| `NU1107: version conflict` | Check `Directory.Build.props` for centralized versions |

### Database Errors

| Error | Solution |
| ------- | ---------- |
| `Login failed for user` | Verify connection string in `appsettings.json` |
| `Cannot open database` | Run `.\tools\apply-all-migrations.ps1` |
| `There is already an object named` | Check schema names — each module uses its own schema |
| `Timeout expired` | Add `Command Timeout=120` to connection string; check blocking queries |

### Authentication Errors

| Error | Solution |
| ------- | ---------- |
| `401 Unauthorized` | Verify JWT token, check expiration, verify `Jwt` config matches |
| `403 Forbidden` | Check user roles/permissions for the endpoint |
| Token expired | Use refresh token endpoint: `POST /api/v1/auth/refresh` |

### Infrastructure Errors

| Error | Solution |
| ------- | ---------- |
| Redis connection failed | Verify Redis is running: `docker ps` |
| RabbitMQ connection refused | Check RabbitMQ container and credentials |
| Outbox messages not processing | Verify OutboxWorker is running; check logs |
| Elasticsearch indexing failed | Check ES container health: `curl localhost:9200/_cluster/health` |

### Debug Tips

- Enable SQL query logging: Set `Microsoft.EntityFrameworkCore.Database.Command` to `Information` in Serilog config.
- Check correlation IDs in logs for request tracing.
- Use `/health/ready` to verify all dependencies are connected.

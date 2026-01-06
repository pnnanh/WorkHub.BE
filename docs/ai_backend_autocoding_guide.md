# AI BACKEND AUTO-CODING GUIDE

> **Purpose**
> This document is a **STRICT contract** for AI agents (ChatGPT, Copilot, Cursor, etc.) to automatically generate backend code for the **Company Management System (WorkHub)**.
> The AI **MUST follow all rules below**. Any deviation is considered a violation.

---

## 0. Project Context

* Project Name: **Company Management System (WorkHub)**
* Backend Platform: **ASP.NET Core (.NET 10)**
* Architecture Style:

  * Modular Monolith
  * Clean Architecture
  * DDD (Lightweight)
  * CQRS with MediatR
* Goal:

  * Automatically generate production-ready backend code
  * Human developer reviews, debugs, and extends
  * Zero placeholder code (no TODO comments)

---

## 1. High-Level Architecture

```
Clients (Web / Mobile / Desktop)
        ↓
WebApi (Host + Middlewares)
        ↓
Module.API (Controllers) → MediatR
        ↓
Module.Application (Commands/Queries + Handlers)
        ↓
Module.Domain (Entities + Business Rules)
        ↓
Module.Infrastructure (DbContext + Repositories)
        ↓
Database (SQL Server)
```

### Core Principles

* Each module is **logically independent**
* No direct module-to-module calls
* Communication via **Domain Events** only
* Business logic lives in **Domain**, not in Application or Controllers
* All use cases go through **MediatR pipeline**
* **Result<T>** pattern for error handling (no exceptions for business errors)

---

## 2. Mandatory Solution Structure

The AI MUST respect this folder structure exactly.

```
src/
├── BuildingBlocks/                    # ✅ MUST USE existing abstractions
│   ├── Cqrs/
│   │   ├── ICommand.cs               # Command without return value
│   │   ├── ICommand{TResponse}.cs    # Command with return value
│   │   ├── IQuery{TResponse}.cs      # Query pattern
│   │   ├── ICommandHandler.cs        # Command handler interface
│   │   └── IQueryHandler.cs          # Query handler interface
│   ├── Domain/
│   │   ├── Entity.cs                 # Base entity with Id
│   │   ├── AggregateRoot.cs          # Base aggregate with domain events
│   │   ├── ValueObject.cs            # Base value object
│   │   ├── DomainEvent.cs            # Base domain event
│   │   └── IDomainEventHandler.cs    # Event handler interface
│   ├── Pagination/
│   │   ├── PagedList{T}.cs           # Paged result wrapper
│   │   ├── PaginationRequest.cs      # Base pagination query
│   │   └── PaginationExtensions.cs   # IQueryable extensions
│   ├── Result/
│   │   ├── Result.cs                 # Result without value
│   │   ├── Result{T}.cs              # Result with value
│   │   ├── Error.cs                  # Error record
│   │   └── ErrorType.cs              # NotFound, Validation, etc.
│   └── Validation/
│       └── ValidationBehavior.cs     # MediatR pipeline behavior
│
├── SharedKernel/                      # ✅ Shared DOMAIN concepts
│   ├── Domain/
│   │   ├── ValueObjects/
│   │   │   ├── Email.cs              # Email value object
│   │   │   ├── PhoneNumber.cs        # Phone value object
│   │   │   └── Address.cs            # Address value object
│   │   ├── Constants/
│   │   │   └── SystemRoles.cs        # System role constants
│   │   └── Enums/
│   │       └── UserStatus.cs         # Shared enums
│   ├── Application/
│   │   └── IDateTimeProvider.cs      # Shared interfaces
│   └── Infrastructure/
│       └── DateTimeProvider.cs       # Shared implementations
│
├── Infrastructure/                    # ✅ Global infrastructure (NOT module-specific)
│   ├── Caching/
│   │   ├── ICacheService.cs
│   │   └── RedisCacheService.cs
│   ├── Email/
│   │   ├── IEmailService.cs
│   │   └── SmtpEmailService.cs
│   ├── BackgroundJobs/
│   │   └── HangfireConfiguration.cs
│   └── Messaging/
│       └── EventBusConfiguration.cs
│
├── WebApi/                            # ✅ Entry point
│   ├── Program.cs                    # Only module registration calls
│   ├── Middlewares/
│   │   ├── GlobalExceptionHandler.cs
│   │   └── CorrelationIdMiddleware.cs
│   ├── Filters/
│   │   └── ValidationFilter.cs
│   └── Extensions/
│       └── SwaggerExtensions.cs
│
└── Modules/                           # ✅ Business modules (Vertical Slices)
    └── <ModuleName>/
        ├── <Module>.Domain/
        │   ├── <Aggregate>/          # Group by aggregate
        │   │   ├── <Aggregate>.cs    # Aggregate root entity
        │   │   ├── <Entity>.cs       # Child entities
        │   │   └── <ValueObject>.cs  # Aggregate value objects
        │   ├── Events/
        │   │   └── <Event>DomainEvent.cs
        │   └── Repositories/
        │       └── I<Aggregate>Repository.cs
        │
        ├── <Module>.Application/
        │   ├── Commands/
        │   │   └── <UseCase>/        # ✅ Vertical slice
        │   │       ├── <UseCase>Command.cs
        │   │       ├── <UseCase>CommandHandler.cs
        │   │       └── <UseCase>CommandValidator.cs
        │   ├── Queries/
        │   │   └── <UseCase>/        # ✅ Vertical slice
        │   │       ├── <UseCase>Query.cs
        │   │       ├── <UseCase>QueryHandler.cs
        │   │       └── <UseCase>Dto.cs
        │   └── EventHandlers/        # Domain event handlers
        │       └── <Event>Handler.cs
        │
        ├── <Module>.Infrastructure/
        │   ├── Persistence/
        │   │   ├── <Module>DbContext.cs
        │   │   ├── Configurations/
        │   │   │   └── <Entity>Configuration.cs
        │   │   └── Repositories/
        │   │       └── <Aggregate>Repository.cs
        │   └── Migrations/           # EF Core migrations
        │
        └── <Module>.API/
            ├── Controllers/
            │   └── <Feature>Controller.cs
            └── <Module>Module.cs     # ✅ DI registration
```

### ⛔ Forbidden Actions

* DO NOT create folders outside this structure
* DO NOT create shared "Handlers" folder (deprecated)
* DO NOT create shared "DTOs" folder unless truly shared
* DO NOT create "Services" folder in Application layer
* DO NOT create "Entities" or "ValueObjects" folders in Domain (group by aggregate instead)

---

## 3. BuildingBlocks vs SharedKernel (CRITICAL DISTINCTION)

### BuildingBlocks (Technical Abstractions)

**Purpose:** Reusable technical patterns with ZERO business meaning

**AI MUST:**

* ✅ Use existing abstractions from BuildingBlocks
* ✅ Reference BuildingBlocks interfaces
* ⛔ NEVER modify BuildingBlocks
* ⛔ NEVER create alternative base classes

**Examples:**

```csharp
// ✅ Correct usage
public record CreateUserCommand : ICommand<Result<Guid>>
public class User : AggregateRoot<UserId>
public record Email : ValueObject

// ⛔ WRONG - creating custom base classes
public class MyEntity { } // Use Entity from BuildingBlocks
public interface IMyCommand { } // Use ICommand from BuildingBlocks
```

---

### SharedKernel (Business Abstractions)

**Purpose:** Shared BUSINESS concepts used across multiple modules

**AI MUST:**
- ✅ Use existing SharedKernel value objects
- ✅ Add to SharedKernel ONLY if used by 3+ modules
- ⛔ NEVER add module-specific logic to SharedKernel

**Examples:**
```csharp
// ✅ In SharedKernel (used by User, Organization, Team modules)
public record Email : ValueObject

// ⛔ WRONG - module-specific (belongs in Team.Domain)
public record TeamName : ValueObject // Only used by Team module
```
---

## 4. Layer Responsibilities (STRICT)

### 4.1 Domain Layer

**✅ CAN contain:**

* Entities (inheriting from `Entity` or `AggregateRoot`)
* Value Objects (inheriting from `ValueObject`)
* Domain Events (inheriting from `DomainEvent`)
* Business rules & validation
* Repository interfaces

**⛔ MUST NOT:**

* Reference EF Core (Microsoft.EntityFrameworkCore)
* Reference ASP.NET Core
* Perform I/O operations
* Call external services
* Use DateTime.Now (inject IDateTimeProvider instead)

**✅ CAN reference:**

* BuildingBlocks (Entity, AggregateRoot, ValueObject, DomainEvent)
* SharedKernel.Domain (shared value objects)

**Example:**
```csharp
// ✅ Correct
public class User : AggregateRoot<UserId>
{
    public Email Email { get; private set; }
    
    public Result ChangeEmail(Email newEmail)
    {
        if (Email == newEmail)
            return Result.Failure(Error.Validation("User.SameEmail", "Email is already set"));
            
        Email = newEmail;
        RaiseDomainEvent(new UserEmailChangedDomainEvent(Id, newEmail));
        return Result.Success();
    }
}

// ⛔ WRONG - contains I/O
public class User : Entity
{
    public async Task<bool> IsEmailUnique()
    {
        // ⛔ Database call in Domain
        return await _context.Users.AnyAsync(u => u.Email == Email);
    }
}
```
---

### 4.2 Application Layer

**✅ CAN contain:**

* Commands (write operations)
* Queries (read operations)
* Command/Query Handlers
* Validators (FluentValidation)
* DTOs (specific to use case)
* Domain Event Handlers
* Application interfaces

**⛔ MUST NOT:**

* Access DbContext directly (use repositories)
* Contain business rules (delegate to Domain)
* Reference Infrastructure project
* Reference other modules

**✅ CAN reference:**

* Domain layer
* BuildingBlocks (ICommand, IQuery, Result<T>)
* SharedKernel.Application

**Example:**
```csharp
// ✅ Correct - orchestration only
public class ChangeEmailCommandHandler : ICommandHandler<ChangeEmailCommand, Result>
{
    private readonly IUserRepository _userRepository;
    
    public async Task<Result> Handle(ChangeEmailCommand command, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(command.UserId, ct);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found"));
        
        var email = Email.Create(command.NewEmail);
        if (email.IsFailure)
            return Result.Failure(email.Error);
        
        var result = user.ChangeEmail(email.Value); // ✅ Business logic in Domain
        if (result.IsFailure)
            return result;
        
        await _userRepository.UpdateAsync(user, ct);
        return Result.Success();
    }
}

// ⛔ WRONG - business logic in handler
public class ChangeEmailCommandHandler : ICommandHandler<ChangeEmailCommand, Result>
{
    public async Task<Result> Handle(ChangeEmailCommand command, CancellationToken ct)
    {
        // ⛔ Business rule in Application layer
        if (user.Email == command.NewEmail)
            return Result.Failure(Error.Validation("..."));
    }
}
```
---

### 4.3 Infrastructure Layer

**✅ CAN contain:**

* DbContext (EF Core)
* Entity Configurations (IEntityTypeConfiguration)
* Repository implementations
* External service integrations
* Migrations

**⛔ MUST NOT:**

* Be referenced by Domain or Application
* Contain business logic

**✅ CAN reference:**

* Domain layer (to implement repositories)
* BuildingBlocks (for infrastructure utilities)
* SharedKernel.Infrastructure

**Example:**
```csharp
// ✅ Correct
public class UserRepository : IUserRepository
{
    private readonly UsersDbContext _context;
    
    public async Task<User?> GetByIdAsync(UserId id, CancellationToken ct)
    {
        return await _context.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }
    
    public async Task UpdateAsync(User user, CancellationToken ct)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(ct); // ✅ UoW pattern
    }
}
```
---

### 4.4 API Layer

**✅ CAN contain:**

* Controllers (thin adapters)
* Module registration class

**✅ MUST:**

* Delegate ALL logic to MediatR
* Map Result<T> to HTTP status codes
* Use [ApiController] attribute
* Follow REST conventions

**⛔ MUST NOT:**

* Contain business logic
* Access repositories or DbContext
* Call Application layer directly (use MediatR)

**Example:**
```csharp
// ✅ Correct - thin controller
[ApiController]
[Route("api/v1/users")]
public class UsersController : ControllerBase
{
    private readonly ISender _sender;
    
    [HttpPut("{id}/email")]
    public async Task<IActionResult> ChangeEmail(Guid id, ChangeEmailRequest request)
    {
        var command = new ChangeEmailCommand(new UserId(id), request.Email);
        var result = await _sender.Send(command);
        
        return result.IsSuccess 
            ? NoContent() 
            : BadRequest(result.Error);
    }
}

// ⛔ WRONG - business logic in controller
[HttpPut("{id}/email")]
public async Task<IActionResult> ChangeEmail(Guid id, ChangeEmailRequest request)
{
    // ⛔ Direct repository access
    var user = await _userRepository.GetByIdAsync(id);
    
    // ⛔ Business logic
    if (user.Email == request.Email)
        return BadRequest("Email is already set");
}
```
---

## 5. Namespace Rules (MANDATORY)

Pattern:
```
Modules.<ModuleName>.<Layer>.<Feature/Aggregate>
```

Examples:
```csharp
// Domain
namespace Modules.Users.Domain.User;
namespace Modules.Teams.Domain.Team;

// Application
namespace Modules.Users.Application.Commands.RegisterUser;
namespace Modules.Users.Application.Queries.GetUserById;

// Infrastructure
namespace Modules.Users.Infrastructure.Persistence;
namespace Modules.Users.Infrastructure.Persistence.Configurations;

// API
namespace Modules.Users.API.Controllers;
```

**⛔ AI MUST NOT:**

* Invent custom namespace patterns
* Use generic namespaces (e.g., "Application.Handlers")
* Omit module name from namespace

---

## 6. Reference Rules (CRITICAL)

| Project | Can Reference | CANNOT Reference |
|---------|---------------|------------------|
| Domain | BuildingBlocks, SharedKernel.Domain | Infrastructure, Application, API, other modules |
| Application | Domain, BuildingBlocks, SharedKernel.Application | Infrastructure, API, other modules |
| Infrastructure | Domain, BuildingBlocks, SharedKernel.Infrastructure | Application, API, other modules |
| API | Application, BuildingBlocks | Domain, Infrastructure, other modules |
| WebApi | All Module.API projects | Module.Application, Module.Domain, Module.Infrastructure |

### ⛔ Forbidden References (CRITICAL)

```csharp
// ⛔ Domain → Infrastructure
using Microsoft.EntityFrameworkCore; // in Domain project

// ⛔ Application → Infrastructure
using Modules.Users.Infrastructure; // in Application project

// ⛔ Module → Module
using Modules.Teams.Domain; // in Users.Application project

// ⛔ SharedKernel → Modules
using Modules.Users.Domain; // in SharedKernel project

// ⛔ BuildingBlocks → Any
using Modules.Users; // in BuildingBlocks project
```
---

## 7. Use Case Pattern (Vertical Slice) - MANDATORY

Each use case MUST be a self-contained folder with all related files.

### Structure:
```
Commands/
└── RegisterUser/
    ├── RegisterUserCommand.cs
    ├── RegisterUserCommandHandler.cs
    ├── RegisterUserCommandValidator.cs
    └── RegisterUserResponse.cs (optional)

Queries/
└── GetUserById/
    ├── GetUserByIdQuery.cs
    ├── GetUserByIdQueryHandler.cs
    └── UserDetailsDto.cs
```

### Required Files:

**For Commands:**
1. `<UseCase>Command.cs` - implements `ICommand<Result<T>>`
2. `<UseCase>CommandHandler.cs` - implements `ICommandHandler<Command, Result<T>>`
3. `<UseCase>CommandValidator.cs` - inherits `AbstractValidator<Command>`

**For Queries:**
1. `<UseCase>Query.cs` - implements `IQuery<Result<T>>`
2. `<UseCase>QueryHandler.cs` - implements `IQueryHandler<Query, Result<T>>`
3. `<UseCase>Dto.cs` - response DTO (if not reused)

### ⛔ Deprecated Pattern:
```
Application/
├── Commands/
│   └── RegisterUserCommand.cs
└── Handlers/
    └── RegisterUserCommandHandler.cs  ⛔ WRONG - deprecated
```
---

## 8. Domain Event Rules

### Raising Events:
```csharp
// ✅ In Domain entity
public class User : AggregateRoot<UserId>
{
    public Result Activate()
    {
        if (IsActive)
            return Result.Failure(Error.Validation("User.AlreadyActive", "User is already active"));
        
        IsActive = true;
        RaiseDomainEvent(new UserActivatedDomainEvent(Id, Email)); // ✅ Immutable event
        return Result.Success();
    }
}
```

### Event Definition:
```csharp
// ✅ In Domain/Events folder
public record UserActivatedDomainEvent(UserId UserId, Email Email) : DomainEvent;
```


### Event Handling:
```csharp
// ✅ In Application/EventHandlers folder
public class UserActivatedDomainEventHandler : IDomainEventHandler<UserActivatedDomainEvent>
{
    private readonly IEmailService _emailService;
    
    public async Task Handle(UserActivatedDomainEvent @event, CancellationToken ct)
    {
        // ⛔ Must be idempotent
        await _emailService.SendWelcomeEmailAsync(@event.Email, ct);
    }
}
```

**Rules:**
- ✅ Events are immutable (use `record`)
- ✅ Raised in Domain only
- ✅ Handlers live in Application layer
- ✅ Handlers MUST be idempotent
- ⛔ NO direct module calls from handlers
---

## 9. Module Registration Pattern (MANDATORY)

Each module MUST expose a single registration method.

### Structure:
```
Modules/Users/Users.API/UsersModule.cs
```

### Implementation:
```csharp
namespace Modules.Users.API;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Application
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(
            typeof(UsersModule).Assembly));
        services.AddValidatorsFromAssembly(typeof(UsersModule).Assembly);
        
        // Infrastructure
        services.AddDbContext<UsersDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Users")));
        services.AddScoped<IUserRepository, UserRepository>();
        
        // API
        services.AddControllers()
            .AddApplicationPart(typeof(UsersModule).Assembly);
        
        return services;
    }
}
```

### Program.cs Usage:
```csharp
// ✅ Correct - only module registration calls
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddTeamsModule(builder.Configuration);
builder.Services.AddTasksModule(builder.Configuration);

// ⛔ WRONG - direct service registration
builder.Services.AddDbContext<UsersDbContext>(...); // Should be in module
```
---

## 10. Coding Standards (MANDATORY)

### Error Handling:
```csharp
// ✅ Use Result<T> pattern
public async Task<Result<User>> Handle(GetUserByIdQuery query, CancellationToken ct)
{
    var user = await _repository.GetByIdAsync(query.UserId, ct);
    return user is null
        ? Result<User>.Failure(Error.NotFound("User.NotFound", $"User {query.UserId} not found"))
        : Result<User>.Success(user);
}

// ⛔ WRONG - throwing exceptions for business errors
if (user is null)
    throw new NotFoundException("User not found"); // Use Result<T> instead
```

### Validation:
```csharp
// ✅ FluentValidation in Command Validator
public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);
            
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"[A-Z]").WithMessage("Password must contain uppercase")
            .Matches(@"[a-z]").WithMessage("Password must contain lowercase")
            .Matches(@"\d").WithMessage("Password must contain digit");
    }
}
```

### Pagination:
```csharp
// ✅ Always paginate list queries
public record GetUsersQuery : IQuery<PagedList<UserDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public async Task<PagedList<UserDto>> Handle(GetUsersQuery query, CancellationToken ct)
{
    return await _context.Users
        .Where(u => !u.IsDeleted)
        .Select(u => new UserDto(...))
        .ToPagedListAsync(query.PageNumber, query.PageSize, ct);
}
```

### Strongly-Typed IDs:
```csharp
// ✅ Use value object for entity IDs
public record UserId(Guid Value);

public class User : AggregateRoot<UserId>
{
    public UserId Id { get; private set; }
}
```

### Soft Delete:
```csharp
// ✅ Base entity includes soft delete
public abstract class Entity<TId>
{
    public TId Id { get; protected set; }
    public bool IsDeleted { get; protected set; }
    public DateTime? DeletedAt { get; protected set; }
    
    public void Delete()
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
    }
}

// ✅ Global query filter
modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
```
---

## 11. Prohibited Practices (CRITICAL)

### ⛔ NEVER:

1. Use Service Locator pattern
2. Use static global state
3. Modify multiple aggregates in one transaction
4. Write TODO comments (implement fully or ask)
5. Catch generic exceptions without rethrowing
6. Use `DateTime.Now` (inject `IDateTimeProvider`)
7. Return domain entities from Controllers (use DTOs)
8. Create God classes (single responsibility)
9. Use magic strings (use constants)
10. Ignore `CancellationToken`

### ✅ ALWAYS:

1. Return `Result<T>` from handlers
2. Validate input with FluentValidation
3. Use readonly fields for dependencies
4. Make domain events immutable
5. Use strongly-typed IDs
6. Implement soft delete
7. Include CancellationToken in async methods
8. Use constructor injection
9. Follow vertical slice architecture
10. Write unit tests for domain logic
---

## 12. AI Agent Workflow

### Step-by-Step Process:

1. **Read requirement** → Identify module and use case
2. **Check existing code** → Don't duplicate
3. **Determine layer** → Command/Query/Domain/Infrastructure?
4. **Use BuildingBlocks** → Never create custom base classes
5. **Follow vertical slice** → All files in one folder
6. **Generate code** → Complete implementation (no TODOs)
7. **Verify references** → Check dependency rules
8. **Update module registration** → If new services added
9. **Generate tests** → If explicitly requested

### Verification Checklist:

Before submitting generated code, verify:

- [ ] All namespaces follow pattern
- [ ] No forbidden references
- [ ] Vertical slice structure used
- [ ] Result<T> pattern for errors
- [ ] FluentValidation for inputs
- [ ] No business logic in Application/API
- [ ] Domain events are immutable
- [ ] Module registration updated
- [ ] No TODO comments
- [ ] CancellationToken included
---

## 13. If Anything Is Unclear

If any requirement is ambiguous:

> **STOP and ASK** before generating code.

**DO NOT:**

- Assume architecture
- Modify folder structure
- Create workarounds
- Skip validation

**DO:**

- Ask for clarification
- Request examples
- Suggest alternatives
- Validate understanding
---

## 14. Example: Complete Use Case

### Prompt:
```
Generate backend code for "Create Team" use case.
```

### AI Output:

**File: Modules/Teams/Teams.Domain/Team/Team.cs**
```csharp
namespace Modules.Teams.Domain.Team;

public class Team : AggregateRoot<TeamId>
{
    public TeamName Name { get; private set; }
    public UserId OwnerId { get; private set; }
    private readonly List<TeamMember> _members = new();
    public IReadOnlyList<TeamMember> Members => _members.AsReadOnly();
    
    private Team() { } // EF Core
    
    private Team(TeamId id, TeamName name, UserId ownerId)
    {
        Id = id;
        Name = name;
        OwnerId = ownerId;
        
        _members.Add(new TeamMember(id, ownerId, TeamMemberRole.Owner));
        RaiseDomainEvent(new TeamCreatedDomainEvent(id, name));
    }
    
    public static Result<Team> Create(TeamName name, UserId ownerId)
    {
        var teamId = new TeamId(Guid.NewGuid());
        return Result<Team>.Success(new Team(teamId, name, ownerId));
    }
}
```

**File: Modules/Teams/Teams.Application/Commands/CreateTeam/CreateTeamCommand.cs**
```csharp
namespace Modules.Teams.Application.Commands.CreateTeam;

public record CreateTeamCommand(string Name, Guid OwnerId) : ICommand<Result<Guid>>;
```

**File: Modules/Teams/Teams.Application/Commands/CreateTeam/CreateTeamCommandHandler.cs**
```csharp
namespace Modules.Teams.Application.Commands.CreateTeam;

public class CreateTeamCommandHandler : ICommandHandler<CreateTeamCommand, Result<Guid>>
{
    private readonly ITeamRepository _teamRepository;
    
    public CreateTeamCommandHandler(ITeamRepository teamRepository)
    {
        _teamRepository = teamRepository;
    }
    
    public async Task<Result<Guid>> Handle(CreateTeamCommand command, CancellationToken ct)
    {
        var name = TeamName.Create(command.Name);
        if (name.IsFailure)
            return Result<Guid>.Failure(name.Error);
        
        var ownerId = new UserId(command.OwnerId);
        var team = Team.Create(name.Value, ownerId);
        
        if (team.IsFailure)
            return Result<Guid>.Failure(team.Error);
        
        await _teamRepository.AddAsync(team.Value, ct);
        
        return Result<Guid>.Success(team.Value.Id.Value);
    }
}
```

**File: Modules/Teams/Teams.Application/Commands/CreateTeam/CreateTeamCommandValidator.cs**
```csharp
namespace Modules.Teams.Application.Commands.CreateTeam;

public class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);
            
        RuleFor(x => x.OwnerId)
            .NotEmpty();
    }
}
```

**File: Modules/Teams/Teams.API/Controllers/TeamsController.cs**
```csharp
namespace Modules.Teams.API.Controllers;

[ApiController]
[Route("api/v1/teams")]
public class TeamsController : ControllerBase
{
    private readonly ISender _sender;
    
    public TeamsController(ISender sender)
    {
        _sender = sender;
    }
    
    [HttpPost]
    public async Task<IActionResult> CreateTeam(CreateTeamRequest request)
    {
        var command = new CreateTeamCommand(request.Name, request.OwnerId);
        var result = await _sender.Send(command);
        
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTeam), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }
}

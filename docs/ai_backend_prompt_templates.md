# AI BACKEND PROMPT TEMPLATES

> **Purpose**  
This document provides **ready-to-use AI prompt templates** for common backend use cases.  
All prompts **MUST be used together with** `AI_BACKEND_AUTOCODING_GUIDE.md`.

---

## 0. HOW TO USE (MANDATORY)

Before using any template below, ALWAYS prepend this line:

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.
```

If the AI violates architecture, STOP and regenerate.

---

## 1. AUTH USE CASE PROMPTS

### 1.1 Register User

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Register User**.

Scope:
- Users module (Domain + Application + Infrastructure + API)

Requirements:
- Create User aggregate root in Domain
- Create RegisterUserCommand with Result<Guid> return type
- Create RegisterUserCommandHandler (orchestration only)
- Create RegisterUserCommandValidator (FluentValidation)
- Password hashing MUST be in Domain layer (User.SetPassword method)
- Email MUST use SharedKernel.Email value object
- Persist via IUserRepository interface
- Raise UserRegisteredDomainEvent
- Return UserId on success
- Follow vertical slice architecture

Output:
- User.cs (Domain aggregate)
- RegisterUserCommand.cs
- RegisterUserCommandHandler.cs
- RegisterUserCommandValidator.cs
- UserRegisteredDomainEvent.cs
- IUserRepository.cs interface
- UsersController.cs endpoint

Forbidden:
- No Infrastructure references in Application
- No business logic in Handler
- No TODO comments
- No exceptions for validation (use Result<T>)
```

---

### 1.2 Login User (JWT)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Login User**.

Scope:
- Auth module (Application + API)
- Cross-reference Users module via events

Requirements:
- Create LoginCommand with Result<LoginResponse> return type
- LoginResponse contains: AccessToken, RefreshToken, ExpiresIn
- Create LoginCommandHandler
- Create LoginCommandValidator
- Validate credentials via IUserRepository (from Users module)
- Verify password hash using User.VerifyPassword (Domain method)
- Generate JWT access token (IJwtTokenGenerator service)
- Generate and store refresh token (IRefreshTokenRepository)
- Use Result<T> pattern for errors (invalid credentials)
- Return 401 Unauthorized for failed login

Output:
- LoginCommand.cs
- LoginCommandHandler.cs
- LoginCommandValidator.cs
- LoginResponse.cs (DTO)
- IJwtTokenGenerator.cs (interface in Application)
- AuthController.cs endpoint

Forbidden:
- No database access in Controller
- No password validation in Application layer
- No plain text passwords
```

---

### 1.3 Refresh Token

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Refresh Access Token**.

Scope:
- Auth module

Requirements:
- Create RefreshTokenCommand with Result<RefreshTokenResponse>
- Validate refresh token (check expiration, signature)
- Rotate refresh token (invalidate old, issue new)
- Re-issue access token
- Use IRefreshTokenRepository
- Implement token rotation for security
- Return 401 if refresh token invalid/expired

Output:
- RefreshTokenCommand.cs
- RefreshTokenCommandHandler.cs
- RefreshTokenCommandValidator.cs
- RefreshToken.cs (Domain entity)
- IRefreshTokenRepository.cs

Security:
- Refresh tokens must be hashed before storage
- Set expiration (e.g., 7 days)
- One-time use only (rotation)
```

---

### 1.4 Logout User

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Logout User**.

Scope:
- Auth module

Requirements:
- Create LogoutCommand with Result return type
- Invalidate refresh token
- Optionally add token to blacklist (Redis cache)
- Return 204 No Content on success

Output:
- LogoutCommand.cs
- LogoutCommandHandler.cs
- LogoutCommandValidator.cs
```

---

## 2. CRUD USE CASE PROMPTS

### 2.1 Create Entity (Aggregate Root)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Create <EntityName>**.

Module: <ModuleName>
Scope: Domain + Application + Infrastructure + API

Requirements:
- Create <EntityName> aggregate root inheriting from AggregateRoot<EntityId>
- Use strongly-typed ID (e.g., TeamId, TaskId)
- Implement factory method Create(...) in Domain
- Validate business rules in Domain (return Result<Entity>)
- Create Create<Entity>Command with Result<Guid> return
- Create Create<Entity>CommandHandler (call domain factory)
- Create Create<Entity>CommandValidator (input validation)
- Raise <Entity>CreatedDomainEvent
- Persist via I<Entity>Repository
- Return entity ID on success
- Add API endpoint (POST /api/v1/<entities>)

Output:
- <EntityName>.cs (aggregate root)
- <EntityId>.cs (strongly-typed ID)
- Create<Entity>Command.cs
- Create<Entity>CommandHandler.cs
- Create<Entity>CommandValidator.cs
- <Entity>CreatedDomainEvent.cs
- I<Entity>Repository.cs
- <Entities>Controller.cs (POST endpoint)

Example for Team:
- Team.cs
- TeamId.cs
- CreateTeamCommand.cs
- CreateTeamCommandHandler.cs
- CreateTeamCommandValidator.cs
- TeamCreatedDomainEvent.cs
- ITeamRepository.cs
- TeamsController.cs
```

---

### 2.2 Update Entity

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Update <EntityName>**.

Module: <ModuleName>
Scope: Domain + Application + API

Requirements:
- Add Update method to <Entity> aggregate root
- Validate state transitions and business rules in Domain
- Create Update<Entity>Command with Result return type
- Create Update<Entity>CommandHandler
- Create Update<Entity>CommandValidator
- Raise <Entity>UpdatedDomainEvent
- Validate ownership/permissions in Handler
- Return 204 No Content on success
- Return 404 if entity not found
- Add API endpoint (PUT /api/v1/<entities>/{id})

Output:
- Update method in <Entity>.cs
- Update<Entity>Command.cs
- Update<Entity>CommandHandler.cs
- Update<Entity>CommandValidator.cs
- <Entity>UpdatedDomainEvent.cs
- PUT endpoint in controller

Validation:
- Check if entity exists
- Verify user has permission to update
- Validate business rules before updating
```

---

### 2.3 Delete Entity (Soft Delete)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Delete <EntityName> (Soft Delete)**.

Module: <ModuleName>
Scope: Domain + Application + API

Requirements:
- Add Delete method to <Entity> aggregate root
- Set IsDeleted flag and DeletedAt timestamp
- Prevent hard delete (no database row removal)
- Create Delete<Entity>Command with Result return type
- Create Delete<Entity>CommandHandler
- Raise <Entity>DeletedDomainEvent
- Add global query filter in DbContext (filter out deleted)
- Return 204 No Content on success
- Add API endpoint (DELETE /api/v1/<entities>/{id})

Output:
- Delete method in <Entity>.cs
- Delete<Entity>Command.cs
- Delete<Entity>CommandHandler.cs
- <Entity>DeletedDomainEvent.cs
- Global query filter in DbContext
- DELETE endpoint in controller

Note:
- Soft delete is default for all aggregates
- Hard delete requires explicit admin action
- Deleted entities excluded from queries automatically
```

---

### 2.4 Get Entity By Id (Query)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Get <EntityName> By Id**.

Module: <ModuleName>
Scope: Application + API

Requirements:
- Create Get<Entity>ByIdQuery with Result<<Entity>Dto>
- Create Get<Entity>ByIdQueryHandler
- Return DTO (not domain entity)
- Map domain entity to DTO in handler
- Return 404 if not found
- No business logic (read-only)
- Add API endpoint (GET /api/v1/<entities>/{id})

Output:
- Get<Entity>ByIdQuery.cs
- Get<Entity>ByIdQueryHandler.cs
- <Entity>DetailsDto.cs
- GET endpoint in controller

Example DTO:
public record TeamDetailsDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    int MemberCount,
    DateTime CreatedAt
);
```

---

### 2.5 Get Paginated List (Query)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Get <EntityName> List (Paginated)**.

Module: <ModuleName>
Scope: Application + API

Requirements:
- Create Get<Entities>Query : IQuery<PagedList<<Entity>Dto>>
- Include PageNumber, PageSize properties (default 1, 20)
- Include optional filters (search, status, etc.)
- Create Get<Entities>QueryHandler
- Use PagedList<T> from BuildingBlocks
- Return DTOs (not domain entities)
- Add sorting support
- Add API endpoint (GET /api/v1/<entities>)

Output:
- Get<Entities>Query.cs
- Get<Entities>QueryHandler.cs
- <Entity>ListItemDto.cs (simplified DTO)
- GET endpoint in controller

Example Query:
public record GetTeamsQuery : IQuery<PagedList<TeamListItemDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public TeamStatus? Status { get; init; }
}

Example Handler:
public async Task<PagedList<TeamListItemDto>> Handle(...)
{
    var query = _context.Teams
        .Where(t => !t.IsDeleted);
    
    if (!string.IsNullOrEmpty(request.SearchTerm))
        query = query.Where(t => t.Name.Contains(request.SearchTerm));
    
    return await query
        .Select(t => new TeamListItemDto(...))
        .ToPagedListAsync(request.PageNumber, request.PageSize, ct);
}
```

---

## 3. EVENT-DRIVEN USE CASE PROMPTS

### 3.1 Domain Event Creation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate a Domain Event for **<EventName>**.

Module: <ModuleName>
Scope: Domain layer only

Requirements:
- Event MUST be immutable (use record)
- Inherit from DomainEvent (BuildingBlocks)
- Include all relevant data (no lazy loading)
- Located in Domain/Events folder
- Raised from aggregate root only
- Name format: <Entity><Action>DomainEvent

Output:
- <Event>DomainEvent.cs in Domain/Events

Example:
public record UserActivatedDomainEvent(
    UserId UserId,
    Email Email,
    DateTime ActivatedAt
) : DomainEvent;

Raise in aggregate:
public Result Activate()
{
    IsActive = true;
    ActivatedAt = DateTime.UtcNow;
    RaiseDomainEvent(new UserActivatedDomainEvent(Id, Email, ActivatedAt));
    return Result.Success();
}
```

---

### 3.2 Domain Event Handler (Same Module)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate Domain Event Handler for **<EventName>** (same module).

Module: <ModuleName>
Scope: Application/EventHandlers

Requirements:
- Create <Event>Handler : IDomainEventHandler<<Event>>
- Handler MUST be idempotent (can execute multiple times safely)
- No direct module calls
- Can call infrastructure services (email, notifications)
- Can publish integration events
- Use proper error handling (Result<T>)

Output:
- <Event>Handler.cs in Application/EventHandlers

Example (send welcome email):
public class UserActivatedDomainEventHandler 
    : IDomainEventHandler<UserActivatedDomainEvent>
{
    private readonly IEmailService _emailService;
    
    public async Task Handle(UserActivatedDomainEvent @event, CancellationToken ct)
    {
        await _emailService.SendWelcomeEmailAsync(
            @event.Email, 
            @event.UserId, 
            ct);
    }
}
```

---

### 3.3 Cross-Module Event Handler

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate cross-module Domain Event Handler for **<EventName>**.

Source Module: <SourceModule>
Target Module: <TargetModule>
Scope: Application/EventHandlers

Requirements:
- Handler in Target module subscribes to Source module event
- Use integration event (not domain event directly)
- Handler MUST be idempotent
- No direct module reference
- Can read from read models
- Can execute commands in target module

Output:
- <Event>IntegrationEventHandler.cs in Target.Application/EventHandlers

Example (Task module reacts to Team deleted):
// In Teams.Domain
public record TeamDeletedDomainEvent(TeamId TeamId) : DomainEvent;

// In Tasks.Application/EventHandlers
public class TeamDeletedIntegrationEventHandler 
    : IIntegrationEventHandler<TeamDeletedIntegrationEvent>
{
    private readonly ISender _sender;
    
    public async Task Handle(TeamDeletedIntegrationEvent @event, CancellationToken ct)
    {
        // Archive all tasks belonging to deleted team
        await _sender.Send(new ArchiveTasksByTeamCommand(@event.TeamId), ct);
    }
}
```

---

## 4. INFRASTRUCTURE PROMPTS

### 4.1 Repository Interface

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate Repository Interface for **<AggregateName>**.

Module: <ModuleName>
Scope: Domain/Repositories

Requirements:
- Located in Domain layer (interface only)
- Name pattern: I<Aggregate>Repository
- Use strongly-typed ID
- Include standard CRUD operations
- Include domain-specific queries
- Return Task<T> for async operations
- Include CancellationToken

Output:
- I<Aggregate>Repository.cs in Domain/Repositories

Example:
public interface ITeamRepository
{
    Task<Team?> GetByIdAsync(TeamId id, CancellationToken ct = default);
    Task<List<Team>> GetByOwnerIdAsync(UserId ownerId, CancellationToken ct = default);
    Task<bool> ExistsAsync(TeamId id, CancellationToken ct = default);
    Task AddAsync(Team team, CancellationToken ct = default);
    Task UpdateAsync(Team team, CancellationToken ct = default);
    Task DeleteAsync(TeamId id, CancellationToken ct = default);
}
```

---

### 4.2 Repository Implementation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core repository implementation for **<AggregateName>**.

Module: <ModuleName>
Scope: Infrastructure/Persistence/Repositories

Requirements:
- Implement I<Aggregate>Repository interface
- Use <Module>DbContext
- Include necessary .Include() for navigation properties
- Call SaveChangesAsync() for write operations
- No business logic
- Use AsNoTracking() for read-only queries

Output:
- <Aggregate>Repository.cs in Infrastructure/Persistence/Repositories

Example:
public class TeamRepository : ITeamRepository
{
    private readonly TeamsDbContext _context;
    
    public TeamRepository(TeamsDbContext context)
    {
        _context = context;
    }
    
    public async Task<Team?> GetByIdAsync(TeamId id, CancellationToken ct = default)
    {
        return await _context.Teams
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }
    
    public async Task AddAsync(Team team, CancellationToken ct = default)
    {
        await _context.Teams.AddAsync(team, ct);
        await _context.SaveChangesAsync(ct);
    }
    
    public async Task UpdateAsync(Team team, CancellationToken ct = default)
    {
        _context.Teams.Update(team);
        await _context.SaveChangesAsync(ct);
    }
}
```

---

### 4.3 EF Core Entity Configuration

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core configuration for **<AggregateName>**.

Module: <ModuleName>
Scope: Infrastructure/Persistence/Configurations

Requirements:
- Implement IEntityTypeConfiguration<<Entity>>
- Use Fluent API (no annotations in Domain)
- Configure table name, schema
- Configure primary key
- Configure value objects as owned entities
- Configure navigation properties
- Add indexes for frequently queried columns
- Set max lengths for strings
- Configure soft delete query filter

Output:
- <Entity>Configuration.cs in Infrastructure/Persistence/Configurations

Example:
public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams", "teams");
        
        builder.HasKey(t => t.Id);
        
        builder.Property(t => t.Id)
            .HasConversion(id => id.Value, value => new TeamId(value));
        
        builder.OwnsOne(t => t.Name, nameBuilder =>
        {
            nameBuilder.Property(n => n.Value)
                .HasColumnName("Name")
                .HasMaxLength(100)
                .IsRequired();
        });
        
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasMany(t => t.Members)
            .WithOne()
            .HasForeignKey("TeamId");
        
        builder.HasQueryFilter(t => !t.IsDeleted);
        
        builder.HasIndex(t => t.Name);
    }
}
```

---

### 4.4 DbContext Setup

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate DbContext for **<ModuleName> Module**.

Scope: Infrastructure/Persistence

Requirements:
- Inherit from DbContext
- Name pattern: <Module>DbContext
- Include DbSet<T> for aggregates only (not child entities)
- Apply all configurations from Assembly
- Override SaveChangesAsync to publish domain events
- Configure schema name
- Add soft delete query filter

Output:
- <Module>DbContext.cs in Infrastructure/Persistence

Example:
public class TeamsDbContext : DbContext
{
    public DbSet<Team> Teams => Set<Team>();
    
    public TeamsDbContext(DbContextOptions<TeamsDbContext> options)
        : base(options)
    {
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("teams");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamsDbContext).Assembly);
        
        base.OnModelCreating(modelBuilder);
    }
    
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Publish domain events before saving
        var domainEvents = ChangeTracker.Entries<AggregateRoot>()
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();
        
        var result = await base.SaveChangesAsync(ct);
        
        // Publish events after successful save
        foreach (var domainEvent in domainEvents)
        {
            await _publisher.Publish(domainEvent, ct);
        }
        
        return result;
    }
}
```

---

## 5. API PROMPTS

### 5.1 REST Controller Generation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate API Controller for **<ModuleName> Module**.

Scope: API/Controllers

Requirements:
- Name pattern: <Entities>Controller
- Inherit from ControllerBase
- Use [ApiController] attribute
- Route pattern: [Route("api/v1/<entities>")]
- Inject ISender (MediatR)
- Thin controller (delegate to MediatR only)
- Map Result<T> to HTTP status codes:
  - Success ? 200 OK / 201 Created / 204 No Content
  - NotFound ? 404 Not Found
  - Validation ? 400 Bad Request
  - Unauthorized ? 401 Unauthorized
  - Forbidden ? 403 Forbidden
- Include XML documentation comments
- Use proper HTTP verbs (GET, POST, PUT, DELETE)

Output:
- <Entities>Controller.cs in API/Controllers

Example:
[ApiController]
[Route("api/v1/teams")]
public class TeamsController : ControllerBase
{
    private readonly ISender _sender;
    
    public TeamsController(ISender sender)
    {
        _sender = sender;
    }
    
    /// <summary>
    /// Create a new team
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateTeam(CreateTeamRequest request)
    {
        var command = new CreateTeamCommand(request.Name, request.OwnerId);
        var result = await _sender.Send(command);
        
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTeam), new { id = result.Value }, result.Value)
            : BadRequest(result.Error);
    }
    
    /// <summary>
    /// Get team by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTeam(Guid id)
    {
        var query = new GetTeamByIdQuery(new TeamId(id));
        var result = await _sender.Send(query);
        
        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }
    
    /// <summary>
    /// Update team
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateTeam(Guid id, UpdateTeamRequest request)
    {
        var command = new UpdateTeamCommand(new TeamId(id), request.Name);
        var result = await _sender.Send(command);
        
        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }
    
    /// <summary>
    /// Delete team (soft delete)
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTeam(Guid id)
    {
        var command = new DeleteTeamCommand(new TeamId(id));
        var result = await _sender.Send(command);
        
        return result.IsSuccess
            ? NoContent()
            : NotFound(result.Error);
    }
    
    /// <summary>
    /// Get paginated list of teams
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTeams(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        var query = new GetTeamsQuery 
        { 
            PageNumber = pageNumber, 
            PageSize = pageSize, 
            SearchTerm = search 
        };
        
        var result = await _sender.Send(query);
        
        return Ok(result);
    }
}
```

---

### 5.2 Request/Response Models

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate Request/Response models for **<UseCase>**.

Scope: API/Contracts or next to Controller

Requirements:
- Separate Request and Response DTOs
- Use record types
- Include validation attributes for documentation
- Request models for POST/PUT
- Response models for GET
- Keep simple (property bags only)

Output:
- <UseCase>Request.cs
- <UseCase>Response.cs

Example:
public record CreateTeamRequest(
    [Required][MaxLength(100)] string Name,
    [Required] Guid OwnerId
);

public record CreateTeamResponse(
    Guid Id,
    string Name,
    Guid OwnerId,
    DateTime CreatedAt
);
```

---

## 6. MODULE REGISTRATION PROMPTS

### 6.1 Generate Module Registration

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate Module Registration for **<ModuleName> Module**.

Scope: <Module>.API/<Module>Module.cs

Requirements:
- Create static class <Module>Module
- Add extension method Add<Module>Module(IServiceCollection, IConfiguration)
- Register Application layer (MediatR, FluentValidation)
- Register Infrastructure layer (DbContext, Repositories)
- Register API layer (Controllers)
- Return IServiceCollection for chaining
- Include module-specific configurations

Output:
- <Module>Module.cs in <Module>.API

Example:
public static class TeamsModule
{
    public static IServiceCollection AddTeamsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Application
        services.AddMediatR(cfg => 
            cfg.RegisterServicesFromAssembly(typeof(TeamsModule).Assembly));
        
        services.AddValidatorsFromAssembly(typeof(TeamsModule).Assembly);
        
        // Infrastructure
        services.AddDbContext<TeamsDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Teams"),
                b => b.MigrationsHistoryTable("__EFMigrationsHistory", "teams")));
        
        services.AddScoped<ITeamRepository, TeamRepository>();
        
        // API
        services.AddControllers()
            .AddApplicationPart(typeof(TeamsModule).Assembly);
        
        return services;
    }
}
```

---

### 6.2 Update Program.cs

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Update Program.cs to register **<ModuleName> Module**.

Requirements:
- ONLY add module registration call
- Do not refactor existing code
- Maintain existing patterns
- Add after other module registrations

Output:
- Single line addition to Program.cs

Example:
// Add this line
builder.Services.AddTeamsModule(builder.Configuration);
```

---

## 7. TESTING PROMPTS

### 7.1 Unit Test for Domain Logic

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate unit tests for **<EntityName> Domain Logic**.

Scope: UnitTests/<Module>.Domain/<Entity>Tests.cs

Requirements:
- Test framework: xUnit
- Test aggregate behavior
- Test business rules validation
- Test domain events raised
- Use AAA pattern (Arrange, Act, Assert)
- Test both success and failure paths

Output:
- <Entity>Tests.cs in UnitTests

Example:
public class TeamTests
{
    [Fact]
    public void Create_WithValidData_ShouldCreateTeam()
    {
        // Arrange
        var name = TeamName.Create("Engineering").Value;
        var ownerId = new UserId(Guid.NewGuid());
        
        // Act
        var result = Team.Create(name, ownerId);
        
        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be(name);
        result.Value.OwnerId.Should().Be(ownerId);
        result.Value.DomainEvents.Should().ContainSingle(e => e is TeamCreatedDomainEvent);
    }
    
    [Fact]
    public void AddMember_WhenAlreadyMember_ShouldFail()
    {
        // Arrange
        var team = CreateTeam();
        var memberId = new UserId(Guid.NewGuid());
        team.AddMember(memberId, TeamMemberRole.Member);
        
        // Act
        var result = team.AddMember(memberId, TeamMemberRole.Member);
        
        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }
}
```

---

### 7.2 Integration Test for Use Case

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate integration test for **<UseCase>**.

Scope: IntegrationTests/<Module>/<UseCase>Tests.cs

Requirements:
- Test complete use case flow
- Use real DbContext (in-memory or test database)
- Test via API endpoint
- Verify database state after operation
- Use WebApplicationFactory
- Clean up after tests

Output:
- <UseCase>Tests.cs in IntegrationTests

Example:
public class CreateTeamTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    
    public CreateTeamTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }
    
    [Fact]
    public async Task CreateTeam_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new CreateTeamRequest("Engineering", Guid.NewGuid());
        
        // Act
        var response = await client.PostAsJsonAsync("/api/v1/teams", request);
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var teamId = await response.Content.ReadFromJsonAsync<Guid>();
        teamId.Should().NotBeEmpty();
    }
}
```

---

## 8. ADVANCED PROMPTS

### 8.1 Batch Operations

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate batch operation for **<Operation>**.

Requirements:
- Create Batch<Operation>Command accepting List<T>
- Process in transaction
- Return List<Result<T>> (partial success support)
- Validate all items before processing
- Rollback on critical errors only

Example:
public record BatchCreateTeamsCommand(List<CreateTeamDto> Teams) 
    : ICommand<List<Result<Guid>>>;
```

---

### 8.2 Filtering and Sorting

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate filterable query for **Get <Entities>**.

Requirements:
- Support multiple filter criteria
- Support sorting by multiple columns
- Support ascending/descending
- Use specification pattern if complex
- Maintain type safety

Example:
public record GetTeamsQuery : IQuery<PagedList<TeamDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public TeamStatus? Status { get; init; }
    public DateTime? CreatedAfter { get; init; }
    public string SortBy { get; init; } = "CreatedAt";
    public bool SortDescending { get; init; } = true;
}
```

---

### 8.3 Background Job

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate background job for **<JobName>**.

Requirements:
- Use Hangfire
- Implement IBackgroundJob interface
- Support retry on failure
- Log execution
- Make idempotent

Output:
- <Job>BackgroundJob.cs in Infrastructure/BackgroundJobs
```

---

## 9. SAFETY CHECK PROMPT

Use this prompt after generation to verify compliance:

```
Review the generated code against AI_BACKEND_AUTOCODING_GUIDE.md.

Check:
1. Namespace pattern correctness
2. Reference rules compliance
3. Vertical slice structure
4. Result<T> usage
5. No business logic in Application/API
6. Domain events are immutable
7. No TODO comments
8. CancellationToken included
9. FluentValidation used
10. BuildingBlocks abstractions used

List any violations found.
Do not rewrite code.
```

---

## 10. QUICK REFERENCE

### Command Template
```csharp
public record <UseCase>Command(...) : ICommand<Result<T>>;
public class <UseCase>CommandHandler : ICommandHandler<Command, Result<T>> { }
public class <UseCase>CommandValidator : AbstractValidator<Command> { }
```

### Query Template
```csharp
public record <UseCase>Query(...) : IQuery<Result<T>>;
public class <UseCase>QueryHandler : IQueryHandler<Query, Result<T>> { }
```

### Controller Template
```csharp
[ApiController]
[Route("api/v1/<entities>")]
public class <Entities>Controller : ControllerBase
{
    private readonly ISender _sender;
    
    [HttpPost]
    public async Task<IActionResult> <Action>(Request request)
    {
        var result = await _sender.Send(new Command(...));
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}
```

---

## 11. GOLDEN RULES

1. **Use AI_BACKEND_AUTOCODING_GUIDE.md** as single source of truth
2. **Result<T>** for all handler return types
3. **Vertical slice** for all use cases
4. **BuildingBlocks** abstractions are mandatory
5. **No business logic** outside Domain
6. **No TODO** comments allowed
7. **CancellationToken** in all async methods
8. **FluentValidation** for all input validation
9. **Soft delete** by default
10. **Module registration** for all new features

---

**END OF DOCUMENT**


# AI Backend Prompt Templates

> **Purpose**  
> This document provides **ready-to-use AI prompt templates** for common backend use cases.  
> All prompts **MUST be used together with** `AI_AUTOCODING_GUIDE.md`.

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## 0. How to Use (MANDATORY)

Before using any template below, **ALWAYS prepend this line:**

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth for WorkHub backend code generation.
```

If the AI violates architecture, **STOP and regenerate**.

---

## 1. Authentication Prompts

### 1.1 Register User

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Register User**.

Scope:
- Auth module (Application layer)
- User module (Domain + Infrastructure)

Requirements:
- Create RegisterCommand, RegisterCommandHandler, RegisterCommandValidator
- Use MediatR
- Password hashing in Domain layer
- Persist user via repository interface
- Raise UserRegisteredDomainEvent
- Return Result<Guid> with new user ID

Output:
- Only generate files related to Register User
- Code must compile
- No TODO comments
```

### 1.2 Login User (JWT)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Login User**.

Scope:
- Auth module only

Requirements:
- Create LoginCommand, LoginCommandHandler, LoginCommandValidator
- Validate credentials via UserRepository
- Generate JWT access token and refresh token
- Raise UserLoggedInDomainEvent
- Return Result<LoginResponse> with tokens

Output:
- Application + API layer only
- Code must compile
```

### 1.3 Refresh Token

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Refresh Token**.

Scope:
- Auth module

Requirements:
- Create RefreshTokenCommand and handler
- Validate refresh token
- Rotate refresh token (invalidate old, create new)
- Re-issue access token
- Raise TokenRefreshedDomainEvent

Output:
- Application + Infrastructure only
```

---

## 2. CRUD Prompts

### 2.1 Create Entity (Aggregate Root)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Create <EntityName>**.

Module: <ModuleName>

Requirements:
- Create AggregateRoot in Domain layer if not exists
- Create Create<Entity>Command, Handler, Validator
- Enforce business rules in Domain (not Handler)
- Raise <Entity>CreatedDomainEvent
- Persist using repository pattern
- Return Result<Guid> with created ID

Output:
- Only files related to Create use case
- Vertical slice structure
- Code must compile
```

### 2.2 Update Entity

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Update <EntityName>**.

Module: <ModuleName>

Requirements:
- Use existing AggregateRoot
- Create Update<Entity>Command, Handler, Validator
- Validate ownership and state in Handler
- Apply changes via aggregate method
- Raise <Entity>UpdatedDomainEvent
- No direct DbContext usage

Output:
- Command + Handler + Validator only
```

### 2.3 Delete Entity (Soft Delete)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Delete <EntityName> (Soft Delete)**.

Module: <ModuleName>

Requirements:
- Implement IsDeleted flag in aggregate
- Create Delete<Entity>Command, Handler, Validator
- Validate authorization
- Call aggregate.MarkAsDeleted() method
- Raise <Entity>DeletedDomainEvent
- Prevent hard delete

Output:
- Domain (aggregate update) + Application changes only
```

### 2.4 Get Entity Details (Query)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Get <EntityName> Details**.

Module: <ModuleName>

Requirements:
- Create Get<Entity>DetailsQuery
- Create Get<Entity>DetailsQueryHandler
- Create <Entity>DetailsDto (response DTO)
- Use IReadStore or Repository for data access
- Return Result<DTO>, not domain entity
- No business logic in handler

Output:
- Query + Handler + DTO in vertical slice folder
```

### 2.5 List Entities (Paginated Query)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **List <EntityName>s** with pagination.

Module: <ModuleName>

Requirements:
- Create List<Entity>sQuery with PageNumber, PageSize, optional filters
- Create List<Entity>sQueryHandler
- Create <Entity>ListItemDto
- Return PagedList<<Entity>ListItemDto>
- Support filtering by common fields
- Optimize query for performance

Output:
- Query + Handler + DTO
```

---

## 3. Domain Event Prompts

### 3.1 Create Domain Event

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate a Domain Event for **<EventName>**.

Module: <ModuleName>

Requirements:
- Event must be immutable (record type)
- Located in Domain/Events/ folder
- Inherit from DomainEvent base class
- Include EventId, OccurredAt from base
- Include relevant entity IDs

Output:
- Domain Event record only
```

### 3.2 Domain Event Handler (Cross-Module)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Domain Event Handler for **<EventName>**.

Target Module: <TargetModuleName> (handles event from <SourceModuleName>)

Requirements:
- Handler in Application/Events/ folder
- Implement INotificationHandler<<EventName>>
- Check idempotency before processing
- Must not call other modules directly
- Can create local entities or publish notifications
- Mark as processed after completion

Output:
- EventHandler class only
```

---

## 4. Infrastructure Prompts

### 4.1 Repository Implementation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core repository implementation for **<AggregateName>**.

Module: <ModuleName>

Requirements:
- Implement I<Aggregate>Repository interface from Domain
- Use <Module>DbContext
- Include async CRUD methods
- No business logic in repository
- Include proper Include() for navigation properties

Output:
- Repository implementation only
```

### 4.2 EF Core Configuration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core configuration for **<EntityName>**.

Module: <ModuleName>

Requirements:
- Create IEntityTypeConfiguration<<Entity>>
- Use Fluent API only (no annotations in Domain)
- Configure table name with schema
- Configure all properties (max length, required, etc.)
- Configure relationships
- Configure indexes for common queries

Output:
- EntityTypeConfiguration class only
```

### 4.3 Database Migration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core migration commands for **<ModuleName>** module.

Requirements:
- Show dotnet ef migrations add command
- Show dotnet ef database update command
- Include correct project paths
- Include migration name convention: <Timestamp>_<Description>

Output:
- CLI commands only
```

---

## 5. API Layer Prompts

### 5.1 Controller Generation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate API Controller for **<ModuleName>** module.

Requirements:
- Thin controller (no business logic)
- Use MediatR ISender for all operations
- Map Request DTOs to Commands/Queries
- Return appropriate HTTP status codes
- Include [Authorize] attributes
- Include Swagger documentation attributes

Output:
- Controller class only
```

### 5.2 Request DTO

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Request DTO for **<ActionName>** endpoint.

Module: <ModuleName>

Requirements:
- Create <Action>Request record
- Include data annotations for basic validation
- Located in API/Requests/ folder
- Matches Command properties

Output:
- Request DTO only
```

---

## 6. GraphQL Prompts (NEW)

### 6.1 GraphQL Type

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate GraphQL Type for **<EntityName>**.

Requirements:
- Create <Entity>Type extending ObjectType<<Entity>Dto>
- Use DTO from Application layer (not domain entity)
- Configure field types explicitly
- Add DataLoader for related entities
- Located in WebApi/GraphQL/Types/

Output:
- GraphQL Type class only
```

### 6.2 GraphQL Query

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Query for **<QueryName>**.

Requirements:
- Add method to Query.cs
- Use MediatR to execute query
- Return DTO (not domain entity)
- Include parameters for filtering
- Add authorization if needed

Output:
- Query method only
```

### 6.3 GraphQL Mutation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Mutation for **<MutationName>**.

Requirements:
- Add method to Mutation.cs
- Create input type if needed
- Use MediatR to execute command
- Return mutation result type
- Handle Result<T> pattern

Output:
- Mutation method only
```

### 6.4 GraphQL Subscription

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Subscription for **<SubscriptionName>**.

Requirements:
- Add method to Subscription.cs
- Use ITopicEventReceiver
- Define topic naming convention
- Include authorization

Output:
- Subscription method only
```

### 6.5 DataLoader

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate DataLoader for **<EntityName>**.

Requirements:
- Create <Entity>sDataLoader in WebApi/GraphQL/DataLoaders/
- Inherit from BatchDataLoader<Guid, <Entity>Dto>
- Use MediatR or ReadStore for batch loading
- Prevent N+1 queries

Output:
- DataLoader class only
```

---

## 7. Background Service Prompts

### 7.1 Scheduled Job Handler

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Scheduled Job Handler for **<JobName>**.

Requirements:
- Implement IScheduledJobHandler
- Define JobType constant
- Process job payload
- Handle errors gracefully
- Located in WorkHub.OutboxWorker/Handlers/

Output:
- Job handler class only
```

### 7.2 Background Service

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Background Service for **<ServiceName>**.

Requirements:
- Inherit from BackgroundService
- Implement ExecuteAsync with cancellation support
- Include configurable interval
- Add proper logging
- Handle exceptions without crashing

Output:
- BackgroundService class only
```

---

## 8. Testing Prompts

### 8.1 Unit Test for Command Handler

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate unit tests for **<CommandName>CommandHandler**.

Requirements:
- Use xUnit framework
- Use NSubstitute for mocking
- Use FluentAssertions
- Test success scenario
- Test validation failures
- Test domain rule violations
- Mock repository and UnitOfWork

Output:
- Test class with all test methods
```

### 8.2 Integration Test for API Endpoint

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate integration test for **<EndpointName>** endpoint.

Requirements:
- Use WebApplicationFactory
- Test happy path
- Test authentication required
- Test validation errors
- Use Testcontainers for database

Output:
- Integration test class
```

---

## 9. Validation Prompts

### 9.1 FluentValidation Validator

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate FluentValidation validator for **<CommandName>Command**.

Requirements:
- Create <Command>Validator class
- Inherit from AbstractValidator<<Command>>
- Include all property validations
- Add custom error messages
- Located with Command in same folder

Output:
- Validator class only
```

---

## 10. Module Registration

### 10.1 Module DI Registration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate or update Module Registration for **<ModuleName>**.

Requirements:
- Create or update <ModuleName>Module.cs
- Register DbContext
- Register repositories
- Register application services
- Register MediatR handlers from assembly
- Register FluentValidation validators

Output:
- Module registration class
```

---

## 11. Safety Check Prompt

Use this prompt **after** any code generation:

```
Review the generated code against AI_AUTOCODING_GUIDE.md.

Check for:
1. Correct namespace pattern
2. Correct layer placement
3. No forbidden references
4. Uses Result<T> for errors
5. DTOs for responses (not entities)
6. Validation included
7. Domain events raised where appropriate

List any violations found.
Do not rewrite code - only identify issues.
```

---

## 12. Quick Reference

### Command Template

```csharp
public sealed record Create<Entity>Command(
    Guid OrganizationId,
    string Name,
    string? Description
) : ICommand<Result<Guid>>;
```

### Query Template

```csharp
public sealed record Get<Entity>DetailsQuery(
    Guid Id
) : IQuery<Result<<Entity>DetailsDto>>;
```

### Handler Template

```csharp
public sealed class Create<Entity>CommandHandler : ICommandHandler<Create<Entity>Command, Result<Guid>>
{
    private readonly I<Entity>Repository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Result<Guid>> Handle(Create<Entity>Command request, CancellationToken ct)
    {
        var entity = <Entity>.Create(request.Name, request.Description);
        if (entity.IsFailure)
            return Result.Failure<Guid>(entity.Error);

        await _repository.AddAsync(entity.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(entity.Value.Id);
    }
}
```

### Validator Template

```csharp
public sealed class Create<Entity>CommandValidator : AbstractValidator<Create<Entity>Command>
{
    public Create<Entity>CommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty()
            .WithMessage("Organization is required");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .WithMessage("Name is required and cannot exceed 200 characters");
    }
}
```

---

## Golden Rule

> If the AI generates code faster than you can review,  
> you are using it correctly.

---

*Last Updated: February 2026 | Version 3.2.0*

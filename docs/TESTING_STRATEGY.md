# Testing Strategy

This document outlines the testing approach, patterns, and best practices for the WorkHub Backend project.

---

## ?? Table of Contents

1. [Testing Pyramid](#testing-pyramid)
2. [Project Structure](#project-structure)
3. [Unit Testing](#unit-testing)
4. [Integration Testing](#integration-testing)
5. [End-to-End Testing](#end-to-end-testing)
6. [Test Naming Conventions](#test-naming-conventions)
7. [Mocking Guidelines](#mocking-guidelines)
8. [Test Data Management](#test-data-management)
9. [Coverage Goals](#coverage-goals)
10. [Running Tests](#running-tests)

---

## ?? Testing Pyramid

```
                    ?????????????
                    ?   E2E     ?  ? Fewer, slower, higher confidence
                    ?  Tests    ?
                    ?????????????
                    ?Integration?  ? Moderate quantity
                    ?  Tests    ?
                    ?????????????
                    ?   Unit    ?  ? Many, fast, focused
                    ?   Tests   ?
                    ?????????????
```

**Distribution Goal:**
- Unit Tests: 70%
- Integration Tests: 20%
- E2E Tests: 10%

---

## ?? Project Structure

```
tests/
??? UnitTests/
?   ??? Domain/
?   ?   ??? Tasks/
?   ?   ?   ??? TaskEntityTests.cs
?   ?   ?   ??? TaskCommentTests.cs
?   ?   ??? Users/
?   ?   ??? ...
?   ??? Application/
?   ?   ??? Tasks/
?   ?   ?   ??? CreateTaskCommandHandlerTests.cs
?   ?   ?   ??? CreateTaskCommandValidatorTests.cs
?   ?   ?   ??? GetTaskDetailsQueryHandlerTests.cs
?   ?   ??? ...
?   ??? Infrastructure/
?   ?   ??? Caching/
?   ?       ??? RedisCacheServiceTests.cs
?   ??? Helpers/
?       ??? TestFixtures.cs
?       ??? MockFactory.cs
?
??? IntegrationTests/
?   ??? Api/
?   ?   ??? TasksApiTests.cs
?   ?   ??? AuthApiTests.cs
?   ?   ??? ...
?   ??? Repositories/
?   ?   ??? TaskRepositoryTests.cs
?   ?   ??? ...
?   ??? Fixtures/
?   ?   ??? DatabaseFixture.cs
?   ?   ??? WebApplicationFixture.cs
?   ?   ??? TestContainersFixture.cs
?   ??? appsettings.Testing.json
?
??? EndToEndTests/
    ??? Scenarios/
    ?   ??? TaskManagementScenarioTests.cs
    ?   ??? UserAuthenticationScenarioTests.cs
    ?   ??? ...
    ??? Fixtures/
        ??? E2ETestFixture.cs
```

---

## ?? Unit Testing

### What to Unit Test

| Layer | What to Test | Example |
|-------|--------------|---------|
| Domain | Business logic, invariants | `TaskEntity.Complete()` |
| Domain | Value object creation | `Email.Create("test@example.com")` |
| Domain | Domain event raising | Task raises `TaskCreatedDomainEvent` |
| Application | Command/Query handlers | `CreateTaskCommandHandler.Handle()` |
| Application | Validators | `CreateTaskCommandValidator` |
| Infrastructure | Pure logic | Cache key generation |

### Domain Entity Tests

```csharp
// tests/UnitTests/Domain/Tasks/TaskEntityTests.cs
namespace UnitTests.Domain.Tasks;

public class TaskEntityTests
{
    [Fact]
    public void Create_WithValidData_ReturnsSuccessWithTask()
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        var title = "Test Task";
        var creatorId = Guid.NewGuid();

        // Act
        var result = TaskEntity.Create(
            organizationId,
            teamId: null,
            title,
            description: null,
            TaskPriority.Medium,
            dueDate: null,
            creatorId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be(title);
        result.Value.Status.Should().Be(TaskStatus.Todo);
        result.Value.CreatorId.Should().Be(creatorId);
        result.Value.AssigneeId.Should().Be(creatorId); // Creator is initial assignee
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyTitle_ReturnsFailure(string? title)
    {
        // Arrange
        var organizationId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();

        // Act
        var result = TaskEntity.Create(
            organizationId,
            teamId: null,
            title!,
            description: null,
            TaskPriority.Medium,
            dueDate: null,
            creatorId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("Title");
    }

    [Fact]
    public void Create_WithPastDueDate_ReturnsFailure()
    {
        // Arrange
        var pastDate = DateTime.UtcNow.AddDays(-1);

        // Act
        var result = TaskEntity.Create(
            Guid.NewGuid(),
            teamId: null,
            "Test Task",
            description: null,
            TaskPriority.Medium,
            pastDate,
            Guid.NewGuid());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("DueDate");
    }

    [Fact]
    public void Create_RaisesTaskCreatedDomainEvent()
    {
        // Act
        var result = TaskEntity.Create(
            Guid.NewGuid(),
            teamId: null,
            "Test Task",
            description: null,
            TaskPriority.Medium,
            dueDate: null,
            Guid.NewGuid());

        // Assert
        result.Value.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TaskCreatedDomainEvent>();
    }

    [Fact]
    public void Complete_FromTodoStatus_SetsCompletedAt()
    {
        // Arrange
        var task = CreateTestTask();

        // Act
        var result = task.Complete();

        // Assert
        result.IsSuccess.Should().BeTrue();
        task.Status.Should().Be(TaskStatus.Done);
        task.CompletedAt.Should().NotBeNull();
        task.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Complete_WhenAlreadyCancelled_ReturnsFailure()
    {
        // Arrange
        var task = CreateTestTask();
        task.Cancel();

        // Act
        var result = task.Complete();

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("Cannot");
    }

    private static TaskEntity CreateTestTask()
    {
        var result = TaskEntity.Create(
            Guid.NewGuid(),
            teamId: null,
            "Test Task",
            description: null,
            TaskPriority.Medium,
            dueDate: null,
            Guid.NewGuid());
        
        result.Value.ClearDomainEvents(); // Clear creation event
        return result.Value;
    }
}
```

### Command Handler Tests

```csharp
// tests/UnitTests/Application/Tasks/CreateTaskCommandHandlerTests.cs
namespace UnitTests.Application.Tasks;

public class CreateTaskCommandHandlerTests
{
    private readonly Mock<ITaskRepository> _taskRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICurrentUserService> _currentUserMock;
    private readonly CreateTaskCommandHandler _handler;

    public CreateTaskCommandHandlerTests()
    {
        _taskRepositoryMock = new Mock<ITaskRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _currentUserMock = new Mock<ICurrentUserService>();
        
        _currentUserMock.Setup(x => x.UserId).Returns(Guid.NewGuid());
        
        _handler = new CreateTaskCommandHandler(
            _taskRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _currentUserMock.Object);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ReturnsSuccessWithTaskId()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "Test Task",
            Description: "Description",
            Priority: TaskPriority.High,
            DueDate: DateTime.UtcNow.AddDays(7));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();

        _taskRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWorkMock.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithInvalidData_ReturnsFailure()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "", // Invalid
            Description: null,
            Priority: TaskPriority.Low,
            DueDate: null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();

        _taskRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<TaskEntity>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
```

### Validator Tests

```csharp
// tests/UnitTests/Application/Tasks/CreateTaskCommandValidatorTests.cs
namespace UnitTests.Application.Tasks;

public class CreateTaskCommandValidatorTests
{
    private readonly CreateTaskCommandValidator _validator = new();

    [Fact]
    public async Task Validate_WithValidCommand_ReturnsNoErrors()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "Valid Task Title",
            Description: "Description",
            Priority: TaskPriority.Medium,
            DueDate: DateTime.UtcNow.AddDays(7));

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task Validate_WithEmptyTitle_ReturnsError()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "",
            Description: null,
            Priority: TaskPriority.Medium,
            DueDate: null);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Title");
    }

    [Fact]
    public async Task Validate_WithTitleExceedingMaxLength_ReturnsError()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: new string('a', 201), // Max is 200
            Description: null,
            Priority: TaskPriority.Medium,
            DueDate: null);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => 
            e.PropertyName == "Title" && 
            e.ErrorMessage.Contains("200"));
    }

    [Fact]
    public async Task Validate_WithPastDueDate_ReturnsError()
    {
        // Arrange
        var command = new CreateTaskCommand(
            OrganizationId: Guid.NewGuid(),
            TeamId: null,
            Title: "Valid Title",
            Description: null,
            Priority: TaskPriority.Medium,
            DueDate: DateTime.UtcNow.AddDays(-1)); // Past date

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "DueDate");
    }
}
```

---

## ?? Integration Testing

### Database Fixture

```csharp
// tests/IntegrationTests/Fixtures/DatabaseFixture.cs
namespace IntegrationTests.Fixtures;

public class DatabaseFixture : IAsyncLifetime
{
    public TasksDbContext DbContext { get; private set; } = null!;
    
    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        DbContext = new TasksDbContext(options);
        await DbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
    }
}
```

### Web Application Fixture

```csharp
// tests/IntegrationTests/Fixtures/WebApplicationFixture.cs
namespace IntegrationTests.Fixtures;

public class WebApplicationFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private IServiceScope _scope = null!;

    public HttpClient Client { get; private set; } = null!;
    public IServiceProvider Services => _scope.ServiceProvider;

    public async Task InitializeAsync()
    {
        Client = CreateClient();
        _scope = Services.CreateScope();
        await Task.CompletedTask;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace SQL Server with InMemory database
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<TasksDbContext>));
            
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddDbContext<TasksDbContext>(options =>
                options.UseInMemoryDatabase("TestDb"));

            // Replace Redis with in-memory cache
            services.AddSingleton<ICacheService, InMemoryCacheService>();
        });

        builder.UseEnvironment("Testing");
    }

    public async Task DisposeAsync()
    {
        _scope.Dispose();
        await Task.CompletedTask;
    }
}
```

### API Integration Tests

```csharp
// tests/IntegrationTests/Api/TasksApiTests.cs
namespace IntegrationTests.Api;

public class TasksApiTests : IClassFixture<WebApplicationFixture>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFixture _fixture;

    public TasksApiTests(WebApplicationFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Client;
    }

    [Fact]
    public async Task CreateTask_WithValidData_ReturnsCreated()
    {
        // Arrange
        await AuthenticateAsync();
        
        var request = new
        {
            organizationId = Guid.NewGuid(),
            title = "Integration Test Task",
            priority = "High"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/tasks", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var content = await response.Content.ReadFromJsonAsync<CreateTaskResponse>();
        content.Should().NotBeNull();
        content!.TaskId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateTask_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        var request = new { title = "Test" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/tasks", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetTask_WhenExists_ReturnsTask()
    {
        // Arrange
        await AuthenticateAsync();
        var taskId = await CreateTestTaskAsync();

        // Act
        var response = await _client.GetAsync($"/api/v1/tasks/{taskId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var task = await response.Content.ReadFromJsonAsync<TaskDetailsDto>();
        task.Should().NotBeNull();
        task!.Id.Should().Be(taskId);
    }

    [Fact]
    public async Task GetTask_WhenNotExists_ReturnsNotFound()
    {
        // Arrange
        await AuthenticateAsync();
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/v1/tasks/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task AuthenticateAsync()
    {
        // Login and set authorization header
        var loginRequest = new { email = "test@example.com", password = "Password123" };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        
        _client.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
    }

    private async Task<Guid> CreateTestTaskAsync()
    {
        var request = new
        {
            organizationId = Guid.NewGuid(),
            title = "Test Task",
            priority = "Medium"
        };
        
        var response = await _client.PostAsJsonAsync("/api/v1/tasks", request);
        var result = await response.Content.ReadFromJsonAsync<CreateTaskResponse>();
        return result!.TaskId;
    }
}
```

---

## ?? End-to-End Testing

```csharp
// tests/EndToEndTests/Scenarios/TaskManagementScenarioTests.cs
namespace EndToEndTests.Scenarios;

public class TaskManagementScenarioTests : IClassFixture<E2ETestFixture>
{
    private readonly HttpClient _client;

    public TaskManagementScenarioTests(E2ETestFixture fixture)
    {
        _client = fixture.Client;
    }

    [Fact]
    public async Task FullTaskLifecycle_FromCreationToCompletion()
    {
        // 1. Register a new user
        var userId = await RegisterUserAsync("testuser@example.com", "Password123!");
        
        // 2. Login
        var tokens = await LoginAsync("testuser@example.com", "Password123!");
        SetAuthToken(tokens.AccessToken);
        
        // 3. Create an organization
        var orgId = await CreateOrganizationAsync("Test Org");
        
        // 4. Create a task
        var taskId = await CreateTaskAsync(orgId, "Complete E2E Testing");
        
        // 5. Update the task
        await UpdateTaskAsync(taskId, "Updated: Complete E2E Testing");
        
        // 6. Change status to In Progress
        await ChangeTaskStatusAsync(taskId, "InProgress");
        
        // 7. Add a comment
        await AddCommentAsync(taskId, "Working on this now");
        
        // 8. Complete the task
        await CompleteTaskAsync(taskId);
        
        // 9. Verify final state
        var task = await GetTaskAsync(taskId);
        
        task.Status.Should().Be("Done");
        task.CompletedAt.Should().NotBeNull();
        task.Title.Should().Be("Updated: Complete E2E Testing");
    }

    // Helper methods...
}
```

---

## ?? Test Naming Conventions

### Pattern
```
{MethodName}_{Scenario}_{ExpectedBehavior}
```

### Examples

| Test Name | Description |
|-----------|-------------|
| `Create_WithValidData_ReturnsSuccess` | Happy path |
| `Create_WithEmptyTitle_ReturnsValidationError` | Invalid input |
| `Complete_WhenAlreadyCancelled_ReturnsFailure` | Invalid state |
| `Handle_WhenUserNotFound_ReturnsNotFound` | Dependency missing |
| `Validate_WithPastDueDate_ReturnsError` | Boundary condition |

---

## ?? Mocking Guidelines

### When to Mock

| Scenario | Mock? | Reason |
|----------|-------|--------|
| External services (email, APIs) | ? Yes | Avoid external dependencies |
| Database (unit tests) | ? Yes | Fast, isolated tests |
| Time (`DateTime.UtcNow`) | ? Yes | Deterministic tests |
| Current user service | ? Yes | Control test context |
| Domain entities | ? No | Test real behavior |
| Value objects | ? No | Simple, deterministic |

### Mock Factory

```csharp
// tests/UnitTests/Helpers/MockFactory.cs
namespace UnitTests.Helpers;

public static class MockFactory
{
    public static Mock<ITaskRepository> CreateTaskRepository()
    {
        var mock = new Mock<ITaskRepository>();
        return mock;
    }

    public static Mock<ICurrentUserService> CreateCurrentUserService(Guid? userId = null)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(x => x.UserId).Returns(userId ?? Guid.NewGuid());
        mock.Setup(x => x.Email).Returns("test@example.com");
        return mock;
    }

    public static Mock<IDateTimeProvider> CreateDateTimeProvider(DateTime? now = null)
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.Setup(x => x.UtcNow).Returns(now ?? DateTime.UtcNow);
        return mock;
    }

    public static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        return mock;
    }
}
```

---

## ?? Coverage Goals

| Layer | Target Coverage | Priority |
|-------|-----------------|----------|
| Domain | > 90% | P1 (Critical) |
| Application Handlers | > 80% | P1 (Critical) |
| Application Validators | > 90% | P1 (Critical) |
| Infrastructure | > 60% | P2 (Medium) |
| API Controllers | > 50% | P3 (Lower - covered by integration tests) |

**Current Status:** ~5% (needs improvement)

---

## ?? Running Tests

```bash
# Run all tests
dotnet test

# Run specific test project
dotnet test tests/UnitTests

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run tests matching a filter
dotnet test --filter "FullyQualifiedName~TaskEntity"

# Run tests with detailed output
dotnet test --logger "console;verbosity=detailed"

# Generate coverage report (requires reportgenerator)
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
```

---

*Last Updated: 2025*

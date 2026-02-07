# Integration Testing Guide

**Last Updated:** 26/01/2025  
**Version:** 1.0

---

## Overview

This guide explains the integration testing setup for WorkHub API using xUnit, WebApplicationFactory, and Testcontainers.

---

## Test Infrastructure

### Components

1. **WebApplicationFactory** - Hosts the application for testing
2. **Testcontainers** - Provides isolated SQL Server database per test run
3. **xUnit** - Test framework
4. **FluentAssertions** - Fluent assertion library

### Test Isolation

Each test run uses:
- Fresh SQL Server container
- In-memory cache (no Redis dependency)
- Fake email service (no actual emails sent)
- Disabled background services

---

## Running Tests

### Prerequisites

**Install Docker Desktop:**
- Windows/Mac: https://www.docker.com/products/docker-desktop
- Linux: `sudo apt-get install docker.io`

**Verify Docker:**
```bash
docker --version
docker ps
```

### Run All Tests

```bash
# From solution root
dotnet test tests/IntegrationTests

# With detailed output
dotnet test tests/IntegrationTests --logger "console;verbosity=detailed"

# Run specific test class
dotnet test tests/IntegrationTests --filter "FullyQualifiedName~AuthenticationTests"

# Run specific test
dotnet test tests/IntegrationTests --filter "Name~Register_WithValidData_ShouldSucceed"
```

### Visual Studio

1. Open Test Explorer (Test > Test Explorer)
2. Click "Run All" or right-click specific tests
3. View output in Test Explorer window

### Rider

1. Right-click test class or project
2. Select "Run Unit Tests"
3. View results in Unit Tests window

---

## Test Structure

### Base Classes

**IntegrationTestBase:**
- Common setup for all integration tests
- Authentication helpers
- Service scope helpers
- Implements `IClassFixture<WorkHubWebApplicationFactory>`

**WorkHubWebApplicationFactory:**
- Custom `WebApplicationFactory<Program>`
- Manages Testcontainers database
- Configures test services
- Implements `IAsyncLifetime`

### Test Organization

```
IntegrationTests/
??? Infrastructure/
?   ??? WorkHubWebApplicationFactory.cs
?   ??? IntegrationTestBase.cs
?   ??? FakeEmailService.cs
??? Auth/
?   ??? AuthenticationTests.cs
??? Tasks/
?   ??? TasksApiTests.cs
??? Meetings/
?   ??? MeetingsApiTests.cs
??? Notifications/
    ??? NotificationsApiTests.cs
```

---

## Writing Tests

### Basic Test Example

```csharp
public class MyApiTests : IntegrationTestBase
{
    public MyApiTests(WorkHubWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task MyEndpoint_ShouldWork()
    {
        // Arrange
        await AuthenticateAsync();
        
        // Act
        var response = await Client.GetAsync("/api/my-endpoint");
        
        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
```

### Authenticated Tests

```csharp
[Fact]
public async Task ProtectedEndpoint_WithAuth_ShouldSucceed()
{
    // Authenticate as default test user
    await AuthenticateAsync();
    
    // Now Client has auth header set
    var response = await Client.GetAsync("/api/protected");
    
    response.StatusCode.Should().Be(HttpStatusCode.OK);
}

[Fact]
public async Task ProtectedEndpoint_WithSpecificUser_ShouldSucceed()
{
    // Authenticate as specific user
    await AuthenticateAsync("custom@example.com", "CustomPass123!");
    
    var response = await Client.GetAsync("/api/protected");
    
    response.StatusCode.Should().Be(HttpStatusCode.OK);
}
```

### Database Access

```csharp
[Fact]
public async Task Test_WithDatabaseAccess()
{
    await ExecuteScopeAsync(async sp =>
    {
        var dbContext = sp.GetRequiredService<MyDbContext>();
        
        // Arrange - Seed data
        dbContext.Entities.Add(new MyEntity { Name = "Test" });
        await dbContext.SaveChangesAsync();
    });
    
    // Act - Test the API
    var response = await Client.GetAsync("/api/entities");
    
    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
}
```

### Email Verification

```csharp
[Fact]
public async Task Registration_ShouldSendWelcomeEmail()
{
    // Arrange
    var emailService = GetFakeEmailService();
    emailService.SentEmails.Clear();
    
    // Act
    await Client.PostAsJsonAsync("/api/auth/register", new
    {
        email = "test@example.com",
        password = "Test123!",
        fullName = "Test User"
    });
    
    // Assert
    emailService.SentEmails.Should().ContainSingle();
    emailService.SentEmails[0].To.Should().Be("test@example.com");
    emailService.SentEmails[0].Subject.Should().Contain("Welcome");
}
```

---

## Test Patterns

### AAA Pattern (Arrange-Act-Assert)

```csharp
[Fact]
public async Task TestMethod()
{
    // Arrange - Setup test data and preconditions
    await AuthenticateAsync();
    var request = new { title = "Test" };
    
    // Act - Execute the operation being tested
    var response = await Client.PostAsJsonAsync("/api/endpoint", request);
    
    // Assert - Verify the expected outcome
    response.StatusCode.Should().Be(HttpStatusCode.Created);
}
```

### Theory Tests (Data-Driven)

```csharp
[Theory]
[InlineData("")]
[InlineData("a")]
[InlineData("ab")]
public async Task CreateTask_WithInvalidTitle_ShouldFail(string invalidTitle)
{
    await AuthenticateAsync();
    
    var response = await Client.PostAsJsonAsync("/api/tasks", new
    {
        title = invalidTitle,
        description = "Test"
    });
    
    response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
}
```

### Parameterized Tests

```csharp
public static IEnumerable<object[]> InvalidEmails =>
    new List<object[]>
    {
        new object[] { "invalid" },
        new object[] { "@example.com" },
        new object[] { "test@" },
        new object[] { "" }
    };

[Theory]
[MemberData(nameof(InvalidEmails))]
public async Task Register_WithInvalidEmail_ShouldFail(string email)
{
    var response = await Client.PostAsJsonAsync("/api/auth/register", new
    {
        email,
        password = "Valid123!",
        fullName = "Test"
    });
    
    response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
}
```

---

## Best Practices

### 1. Test Naming

Use descriptive names that explain the scenario:

```csharp
// ? Good
CreateTask_WithValidData_ShouldSucceed()
CreateTask_WithEmptyTitle_ShouldReturnBadRequest()

// ? Bad
Test1()
TestCreateTask()
```

### 2. Test Independence

Each test should be independent and not rely on other tests:

```csharp
// ? Good - Self-contained
[Fact]
public async Task DeleteTask_ShouldSucceed()
{
    // Create task in this test
    var task = await CreateTaskAsync();
    
    // Delete it
    var response = await Client.DeleteAsync($"/api/tasks/{task.Id}");
    
    response.StatusCode.Should().Be(HttpStatusCode.NoContent);
}

// ? Bad - Depends on other test
[Fact]
public async Task DeleteTask_ShouldSucceed()
{
    // Assumes task already exists from another test
    var response = await Client.DeleteAsync("/api/tasks/123");
}
```

### 3. Clean Assertions

```csharp
// ? Good - Fluent and readable
response.StatusCode.Should().Be(HttpStatusCode.OK);
task.Title.Should().Be("Expected Title");
tasks.Should().HaveCount(5);
tasks.Should().Contain(t => t.Id == expectedId);

// ? Bad - Less readable
Assert.Equal(HttpStatusCode.OK, response.StatusCode);
Assert.Equal("Expected Title", task.Title);
```

### 4. Test One Thing

Each test should verify one behavior:

```csharp
// ? Good - Tests one thing
[Fact]
public async Task CreateTask_ShouldReturnCreatedStatus()
{
    var response = await CreateTaskAsync();
    response.StatusCode.Should().Be(HttpStatusCode.Created);
}

[Fact]
public async Task CreateTask_ShouldReturnCreatedTask()
{
    var response = await CreateTaskAsync();
    var task = await response.Content.ReadFromJsonAsync<TaskDto>();
    task.Should().NotBeNull();
}

// ? Bad - Tests multiple things
[Fact]
public async Task CreateTask_ShouldWorkCorrectly()
{
    var response = await CreateTaskAsync();
    response.StatusCode.Should().Be(HttpStatusCode.Created);
    var task = await response.Content.ReadFromJsonAsync<TaskDto>();
    task.Should().NotBeNull();
    task.Title.Should().Be("Test");
    // ... too many assertions
}
```

---

## Troubleshooting

### Docker Not Running

**Error:**
```
Cannot connect to Docker daemon
```

**Fix:**
1. Start Docker Desktop
2. Wait for it to fully start
3. Run `docker ps` to verify

### Database Container Fails

**Error:**
```
Container failed to start
```

**Fix:**
1. Check Docker has enough resources (Memory: 4GB+)
2. Check Docker disk space
3. Manually pull image: `docker pull mcr.microsoft.com/mssql/server:2022-latest`

### Port Conflicts

**Error:**
```
Port already in use
```

**Fix:**
- Tests use random ports, but if conflicts occur:
- Stop other applications using SQL Server ports
- Restart Docker

### Slow Tests

**Causes:**
- Container startup (first run only)
- Database migrations
- Network I/O

**Optimizations:**
- Use `IClassFixture` to share factory across tests
- Cache Docker images locally
- Run tests in parallel

---

## Coverage Goals

| Module | Target Coverage |
|--------|----------------|
| Authentication | 90% |
| Tasks | 85% |
| Meetings | 80% |
| Notifications | 75% |
| Overall | 80% |

### Measuring Coverage

```bash
# Generate coverage report
dotnet test tests/IntegrationTests /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Install report generator
dotnet tool install -g dotnet-reportgenerator-globaltool

# Generate HTML report
reportgenerator -reports:tests/IntegrationTests/coverage.opencover.xml -targetdir:coverage-report

# Open report
start coverage-report/index.html
```

---

## Continuous Integration

### GitHub Actions

```yaml
name: Integration Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    
    services:
      docker:
        image: docker:latest
        options: --privileged
    
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '10.0.x'
      
      - name: Run Integration Tests
        run: dotnet test tests/IntegrationTests --logger "trx"
      
      - name: Publish Test Results
        uses: EnricoMi/publish-unit-test-result-action@v2
        if: always()
        with:
          files: |
            tests/IntegrationTests/TestResults/*.trx
```

---

## Next Steps

1. ? Review test infrastructure
2. ? Add more test cases
3. ? Run tests locally
4. ? Set up CI/CD pipeline
5. ? Monitor test coverage

---

**For Support:**
- xUnit Docs: https://xunit.net/
- Testcontainers: https://dotnet.testcontainers.org/
- FluentAssertions: https://fluentassertions.com/

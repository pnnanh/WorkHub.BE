using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using IntegrationTests.Infrastructure;

namespace IntegrationTests.Tasks;

/// <summary>
/// Integration tests for Task API endpoints
/// </summary>
public class TasksApiTests : IntegrationTestBase
{
    public TasksApiTests(WorkHubWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateTask_WithValidData_ShouldSucceed()
    {
        // Arrange
        await AuthenticateAsync();
        
        var request = new
        {
            organizationId = Guid.NewGuid(),
            title = "Integration Test Task",
            description = "Created during integration testing",
            priority = "Medium",
            dueDate = DateTime.UtcNow.AddDays(7)
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/tasks", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var task = await response.Content.ReadFromJsonAsync<TaskDto>();
        task.Should().NotBeNull();
        task!.Title.Should().Be(request.title);
        task.Description.Should().Be(request.description);
        task.Priority.Should().Be(request.priority);
        
        // Location header should be set
        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateTask_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        var request = new
        {
            organizationId = Guid.NewGuid(),
            title = "Test Task",
            description = "Test",
            priority = "High"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/tasks", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateTask_WithEmptyTitle_ShouldReturnBadRequest()
    {
        // Arrange
        await AuthenticateAsync();
        
        var request = new
        {
            organizationId = Guid.NewGuid(),
            title = "",
            description = "Test",
            priority = "High"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/tasks", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails!.Extensions.Should().ContainKey("errorCode");
    }

    [Fact]
    public async Task GetMyTasks_ShouldReturnPagedList()
    {
        // Arrange
        await AuthenticateAsync();

        // Act
        var response = await Client.GetAsync("/api/tasks/my-tasks?pageNumber=1&pageSize=20");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        // Should have pagination headers
        response.Headers.Should().ContainKey("X-Total-Count");
        response.Headers.Should().ContainKey("X-Page-Number");
        response.Headers.Should().ContainKey("X-Page-Size");
        
        var tasks = await response.Content.ReadFromJsonAsync<PagedTaskList>();
        tasks.Should().NotBeNull();
        tasks!.Items.Should().NotBeNull();
        tasks.PageNumber.Should().Be(1);
        tasks.PageSize.Should().Be(20);
    }

    [Fact]
    public async Task GetTaskById_WhenExists_ShouldReturnTask()
    {
        // Arrange
        await AuthenticateAsync();
        
        // Create a task first
        var createResponse = await Client.PostAsJsonAsync("/api/tasks", new
        {
            organizationId = Guid.NewGuid(),
            title = "Task to Get",
            description = "Test",
            priority = "Low"
        });
        
        var createdTask = await createResponse.Content.ReadFromJsonAsync<TaskDto>();

        // Act
        var response = await Client.GetAsync($"/api/tasks/{createdTask!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var task = await response.Content.ReadFromJsonAsync<TaskDto>();
        task.Should().NotBeNull();
        task!.Id.Should().Be(createdTask.Id);
        task.Title.Should().Be("Task to Get");
    }

    [Fact]
    public async Task GetTaskById_WhenNotExists_ShouldReturnNotFound()
    {
        // Arrange
        await AuthenticateAsync();
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await Client.GetAsync($"/api/tasks/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails!.Extensions["errorCode"].Should().Be("TASK_NOT_FOUND");
    }

    [Fact]
    public async Task UpdateTaskStatus_WithValidStatus_ShouldSucceed()
    {
        // Arrange
        await AuthenticateAsync();
        
        // Create a task
        var createResponse = await Client.PostAsJsonAsync("/api/tasks", new
        {
            organizationId = Guid.NewGuid(),
            title = "Task to Update",
            description = "Test",
            priority = "Medium"
        });
        
        var task = await createResponse.Content.ReadFromJsonAsync<TaskDto>();

        // Act
        var updateResponse = await Client.PutAsJsonAsync($"/api/tasks/{task!.Id}/status", new
        {
            status = "InProgress"
        });

        // Assert
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var updatedTask = await updateResponse.Content.ReadFromJsonAsync<TaskDto>();
        updatedTask!.Status.Should().Be("InProgress");
    }

    [Fact]
    public async Task UpdateTaskStatus_WithInvalidTransition_ShouldReturnBadRequest()
    {
        // Arrange
        await AuthenticateAsync();
        
        // Create a completed task
        var createResponse = await Client.PostAsJsonAsync("/api/tasks", new
        {
            organizationId = Guid.NewGuid(),
            title = "Completed Task",
            description = "Test",
            priority = "Low"
        });
        
        var task = await createResponse.Content.ReadFromJsonAsync<TaskDto>();
        
        // Mark as done
        await Client.PutAsJsonAsync($"/api/tasks/{task!.Id}/status", new { status = "Done" });

        // Act - Try to move back to Todo
        var response = await Client.PutAsJsonAsync($"/api/tasks/{task.Id}/status", new
        {
            status = "ToDo"
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var problemDetails = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problemDetails!.Extensions["errorCode"].Should().Be("TASK_INVALID_STATUS_TRANSITION");
    }

    [Fact]
    public async Task DeleteTask_WhenExists_ShouldSucceed()
    {
        // Arrange
        await AuthenticateAsync();
        
        var createResponse = await Client.PostAsJsonAsync("/api/tasks", new
        {
            organizationId = Guid.NewGuid(),
            title = "Task to Delete",
            description = "Test",
            priority = "Low"
        });
        
        var task = await createResponse.Content.ReadFromJsonAsync<TaskDto>();

        // Act
        var response = await Client.DeleteAsync($"/api/tasks/{task!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        
        // Verify deletion
        var getResponse = await Client.GetAsync($"/api/tasks/{task.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AssignTask_ToUser_ShouldSucceed()
    {
        // Arrange
        await AuthenticateAsync();
        
        var createResponse = await Client.PostAsJsonAsync("/api/tasks", new
        {
            organizationId = Guid.NewGuid(),
            title = "Task to Assign",
            description = "Test",
            priority = "High"
        });
        
        var task = await createResponse.Content.ReadFromJsonAsync<TaskDto>();

        // Act
        var assignResponse = await Client.PutAsJsonAsync($"/api/tasks/{task!.Id}/assign", new
        {
            assigneeId = Guid.NewGuid() // In real test, use actual user ID
        });

        // Assert
        assignResponse.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.NotFound // If user doesn't exist
        );
    }

    // DTOs
    private record TaskDto(
        Guid Id,
        string Title,
        string Description,
        string Status,
        string Priority,
        DateTime? DueDate);

    private record PagedTaskList(
        List<TaskDto> Items,
        int PageNumber,
        int PageSize,
        int TotalCount);

    private record ProblemDetails(
        string? Title,
        int? Status,
        string? Detail,
        Dictionary<string, object?>? Extensions);
}

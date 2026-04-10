using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;
using System.Net.Http.Json;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkCancelTasks;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;

namespace IntegrationTests.Tasks;

public class TaskBulkEndpointsTests
{
    [Fact(DisplayName = "TASKS-INT-01 Bulk status endpoint dispatches command")]
    public async Task BulkUpdateStatus_ShouldReturnNoContent()
    {
        var taskIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkUpdateTaskStatusCommand command when command.TaskIds.SequenceEqual(taskIds) && command.NewStatus == TaskStatusEnum.InProgress => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsJsonAsyncCt("/api/v1/tasks/bulk/status", new { taskIds, newStatus = TaskStatusEnum.InProgress });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }

    [Fact(DisplayName = "TASKS-INT-02 Bulk assign endpoint dispatches command")]
    public async Task BulkAssign_ShouldReturnNoContent()
    {
        var taskIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var assigneeId = Guid.NewGuid();
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkAssignTaskCommand command when command.TaskIds.SequenceEqual(taskIds) && command.AssigneeId == assigneeId => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsJsonAsyncCt("/api/v1/tasks/bulk/assign", new { taskIds, assigneeId });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }

    [Fact(DisplayName = "TASKS-INT-03 Bulk cancel endpoint dispatches command")]
    public async Task BulkCancel_ShouldReturnNoContent()
    {
        var taskIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() };
        var invoked = false;

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkCancelTasksCommand command when command.TaskIds.SequenceEqual(taskIds) => MarkInvoked(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt("/api/v1/tasks/bulk/cancel", new { taskIds });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        invoked.Should().BeTrue();

        Result MarkInvoked()
        {
            invoked = true;
            return Result.Success();
        }
    }
}

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tasks.Application.Commands.AddComment;
using Tasks.Application.Commands.AssignTask;
using Tasks.Application.Commands.CancelTask;
using Tasks.Application.Commands.ChangeTaskStatus;
using Tasks.Application.Commands.CompleteTask;
using Tasks.Application.Commands.CreateTask;
using Tasks.Application.Commands.UpdateTask;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.GetTaskDetails;
using Tasks.Application.Queries.ListTasks;
using SharedKernel.Interfaces;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.API.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly ISender _sender;

    public TasksController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request, CancellationToken cancellationToken)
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
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTaskDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateTask(Guid id, [FromBody] UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateTaskCommand(
            id,
            request.Title,
            request.Description,
            request.Priority,
            request.DueDate);

        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> CancelTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new CancelTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/assign")]
    public async Task<IActionResult> AssignTask(Guid id, [FromBody] AssignTaskRequest request, CancellationToken cancellationToken)
    {
        var command = new AssignTaskCommand(id, request.AssigneeId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> ChangeTaskStatus(Guid id, [FromBody] ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var command = new ChangeTaskStatusCommand(id, request.NewStatus);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> CompleteTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new CompleteTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken cancellationToken)
    {
        var command = new AddCommentCommand(id, request.Content);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpGet("{id:guid}/comments")]
    public async Task<IActionResult> GetComments(
        Guid id,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskCommentsQuery(id, pageNumber > 0 ? pageNumber : 1, pageSize > 0 ? pageSize : 10);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet]
    public async Task<IActionResult> ListTasks(
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? teamId,
        [FromQuery] TaskStatusEnum? status,
        [FromQuery] TaskPriorityEnum? priority,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        var query = new ListTasksQuery(
            organizationId,
            teamId,
            status,
            priority,
            pageNumber > 0 ? pageNumber : 1,
            pageSize > 0 ? pageSize : 10);
        
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("my")]
    public async Task<IActionResult> ListMyTasks(
        [FromServices] ICurrentUserService currentUserService,
        [FromQuery] TaskStatusEnum? status,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var query = new ListTasksQuery(
            null,
            null,
            status,
            null,
            pageNumber > 0 ? pageNumber : 1,
            pageSize > 0 ? pageSize : 10);
        
        // Note: For now using same query, in real app would filter by userId
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }
}

// Request DTOs
public record CreateTaskRequest(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriorityEnum Priority,
    DateTime? DueDate);

public record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriorityEnum Priority,
    DateTime? DueDate);

public record AssignTaskRequest(Guid AssigneeId);

public record ChangeTaskStatusRequest(TaskStatusEnum NewStatus);

public record AddCommentRequest(string Content);

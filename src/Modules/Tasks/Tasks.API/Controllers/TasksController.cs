using System;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel.Authorization;
using SharedKernel.Interfaces;
using Tasks.API.Requests;
using Tasks.Application.Commands.AddChecklistItem;
using Tasks.Application.Commands.AddComment;
using Tasks.Application.Commands.AddTaskAttachment;
using Tasks.Application.Commands.AssignTask;
using Tasks.Application.Commands.CancelTask;
using Tasks.Application.Commands.ChangeTaskStatus;
using Tasks.Application.Commands.CompleteTask;
using Tasks.Application.Commands.CreateTask;
using Tasks.Application.Commands.DeleteChecklistItem;
using Tasks.Application.Commands.DeleteComment;
using Tasks.Application.Commands.DuplicateTask;
using Tasks.Application.Commands.RemoveReminder;
using Tasks.Application.Commands.SetReminder;
using Tasks.Application.Commands.ToggleChecklistItem;
using Tasks.Application.Commands.UnassignTask;
using Tasks.Application.Commands.UpdateComment;
using Tasks.Application.Commands.UpdateTask;
using Tasks.Application.Queries.GetOverdueTasks;
using Tasks.Application.Queries.GetTaskAttachments;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.GetTaskDetails;
using Tasks.Application.Queries.GetTaskHistory;
using Tasks.Application.Queries.GetTaskStatistics;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.API.Controllers;

[ApiController]
[Route("api/v1/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _currentUserService;

    public TasksController(ISender sender, ICurrentUserService currentUserService)
    {
        _sender = sender;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Policy = Permissions.TaskCreate)]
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
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetTaskDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : NotFound(result.Error);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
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
    [Authorize(Policy = Permissions.TaskDelete)]
    public async Task<IActionResult> CancelTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new CancelTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/assign")]
    [Authorize(Policy = Permissions.TaskAssign)]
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
    [Authorize(Policy = Permissions.TaskComplete)]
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

    [HttpPut("{id:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> UpdateComment(Guid id, Guid commentId, [FromBody] UpdateCommentRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateCommentCommand(id, commentId, request.Content);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(Guid id, Guid commentId, CancellationToken cancellationToken)
    {
        var command = new DeleteCommentCommand(id, commentId);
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

    [HttpPost("{id:guid}/checklist")]
    public async Task<IActionResult> AddChecklistItem(Guid id, [FromBody] AddChecklistItemRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new InvalidOperationException("User must be authenticated");
        var command = new AddChecklistItemCommand(id, request.Description, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetTaskDetails), new { id }, new { itemId = result.Value })
            : BadRequest(result.Error);
    }

    [HttpPut("{id:guid}/checklist/{itemId:guid}/toggle")]
    public async Task<IActionResult> ToggleChecklistItem(Guid id, Guid itemId, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new InvalidOperationException("User must be authenticated");
        var command = new ToggleChecklistItemCommand(id, itemId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}/checklist/{itemId:guid}")]
    public async Task<IActionResult> DeleteChecklistItem(Guid id, Guid itemId, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new InvalidOperationException("User must be authenticated");
        var command = new DeleteChecklistItemCommand(id, itemId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpPost("{id:guid}/reminder")]
    public async Task<IActionResult> SetReminder(Guid id, [FromBody] SetReminderRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new InvalidOperationException("User must be authenticated");
        var command = new SetReminderCommand(id, request.ReminderAt, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
            : BadRequest(result.Error);
    }

    [HttpDelete("{id:guid}/reminder")]
    public async Task<IActionResult> RemoveReminder(Guid id, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId ?? throw new InvalidOperationException("User must be authenticated");
        var command = new RemoveReminderCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.IsSuccess
            ? NoContent()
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

    [HttpGet("search")]
    public async Task<IActionResult> SearchTasks(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid? teamId,
        [FromQuery] Guid? assigneeId,
        [FromQuery] TaskStatusEnum? status,
        [FromQuery] TaskPriorityEnum? priority,
        [FromQuery] DateTime? dueDateFrom,
        [FromQuery] DateTime? dueDateTo,
        [FromQuery] string? searchTerm,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        var query = new SearchTasksQuery(
            organizationId,
            teamId,
            assigneeId,
            status,
            priority,
            dueDateFrom,
            dueDateTo,
            searchTerm,
            pageNumber > 0 ? pageNumber : 1,
            pageSize > 0 ? pageSize : 20);

        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdueTasks(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid? teamId,
        [FromQuery] Guid? assigneeId,
        CancellationToken cancellationToken)
    {
        var query = new GetOverdueTasksQuery(organizationId, teamId, assigneeId);
        var result = await _sender.Send(query, cancellationToken);

        return result.IsSuccess
            ? Ok(result.Value)
            : BadRequest(result.Error);
    }

    [HttpGet("statistics")]
        public async Task<IActionResult> GetTaskStatistics(
            [FromQuery] Guid organizationId,
            [FromQuery] Guid? teamId,
            CancellationToken cancellationToken)
        {
            var query = new GetTaskStatisticsQuery(organizationId, teamId);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpGet("{id:guid}/history")]
        public async Task<IActionResult> GetTaskHistory(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTaskHistoryQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpPost("{id:guid}/duplicate")]
        public async Task<IActionResult> DuplicateTask(Guid id, CancellationToken cancellationToken)
        {
            var command = new DuplicateTaskCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? CreatedAtAction(nameof(GetTaskDetails), new { id = result.Value }, result.Value)
                : BadRequest(result.Error);
        }

        [HttpPut("{id:guid}/unassign")]
        public async Task<IActionResult> UnassignTask(Guid id, CancellationToken cancellationToken)
        {
            var command = new UnassignTaskCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }

        [HttpGet("{id:guid}/attachments")]
        public async Task<IActionResult> GetTaskAttachments(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTaskAttachmentsQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : BadRequest(result.Error);
        }

        [HttpPost("{id:guid}/attachments")]
        public async Task<IActionResult> AddTaskAttachment(
            Guid id,
            [FromBody] AddTaskAttachmentRequest request,
            CancellationToken cancellationToken)
        {
            var command = new AddTaskAttachmentCommand(id, request.FileId);
            var result = await _sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? NoContent()
                : BadRequest(result.Error);
        }
    }

using System;
using BuildingBlocks.Api;
using BuildingBlocks.Results;
using BuildingBlocks.Cqrs;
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
using Tasks.Application.Commands.ReopenTask;
using Tasks.Application.Commands.DeleteChecklistItem;
using Tasks.Application.Commands.DeleteComment;
using Tasks.Application.Commands.DuplicateTask;
using Tasks.Application.Commands.AddLabel;
using Tasks.Application.Commands.RemoveLabel;
using Tasks.Application.Commands.ReorderChecklistItems;
using Tasks.Application.Commands.RemoveReminder;
using Tasks.Application.Commands.SetReminder;
using Tasks.Application.Commands.ToggleChecklistItem;
using Tasks.Application.Commands.UnassignTask;
using Tasks.Application.Commands.UpdateComment;
using Tasks.Application.Commands.UpdateTask;
using Tasks.Application.Commands.BulkUpdateTaskStatus;
using Tasks.Application.Commands.BulkAssignTask;
using Tasks.Application.Commands.BulkCancelTasks;
using Tasks.Application.Commands.BulkDeleteTasks;
using Tasks.Application.Commands.AddTaskBlocker;
using Tasks.Application.Commands.RemoveTaskBlocker;
using Tasks.Application.Queries.GetOverdueTasks;
using Tasks.Application.Queries.GetTaskAttachments;
using Tasks.Application.Queries.GetTaskComments;
using Tasks.Application.Queries.GetTaskDetails;
using Tasks.Application.Queries.GetTaskHistory;
using Tasks.Application.Queries.GetTaskStatistics;
using Tasks.Application.Queries.ListTasks;
using Tasks.Application.Queries.SearchTasks;
using Tasks.Application.ReadStores;
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
using TaskPriorityEnum = SharedKernel.Domain.Enums.TaskPriority;

namespace Tasks.API.Controllers;

[ApiController]
[Route("api/v1/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly IRequestSender _sender;
    private readonly ICurrentUserService _currentUserService;

    public TasksController(IRequestSender sender, ICurrentUserService currentUserService)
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
            request.DueDate,
            request.AssigneeId);

        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetTaskDetails), new { id = value }, value));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetTaskDetails(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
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

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.TaskDelete)]
    public async Task<IActionResult> CancelTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new CancelTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/assign")]
    [Authorize(Policy = Permissions.TaskAssign)]
    public async Task<IActionResult> AssignTask(Guid id, [FromBody] AssignTaskRequest request, CancellationToken cancellationToken)
    {
        var command = new AssignTaskCommand(id, request.AssigneeId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> ChangeTaskStatus(Guid id, [FromBody] ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var command = new ChangeTaskStatusCommand(id, request.NewStatus);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Policy = Permissions.TaskComplete)]
    public async Task<IActionResult> CompleteTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new CompleteTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/reopen")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> ReopenTask(Guid id, CancellationToken cancellationToken)
    {
        var command = new ReopenTaskCommand(id);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken cancellationToken)
    {
        var command = new AddCommentCommand(id, request.Content, request.MentionedUserIds);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/comments/{commentId:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> UpdateComment(Guid id, Guid commentId, [FromBody] UpdateCommentRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateCommentCommand(id, commentId, request.Content);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/comments/{commentId:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> DeleteComment(Guid id, Guid commentId, CancellationToken cancellationToken)
    {
        var command = new DeleteCommentCommand(id, commentId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet("{id:guid}/comments")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetComments(
        Guid id,
        [FromQuery] int pageNumber,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken)
    {
        var query = new GetTaskCommentsQuery(id, pageNumber > 0 ? pageNumber : 1, pageSize > 0 ? pageSize : 10);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpPost("{id:guid}/checklist")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> AddChecklistItem(Guid id, [FromBody] AddChecklistItemRequest request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new AddChecklistItemCommand(id, request.Description, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetTaskDetails), new { id }, new { itemId = value }));
    }

    [HttpPut("{id:guid}/checklist/{itemId:guid}/toggle")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> ToggleChecklistItem(Guid id, Guid itemId, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new ToggleChecklistItemCommand(id, itemId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/checklist/{itemId:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> DeleteChecklistItem(Guid id, Guid itemId, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new DeleteChecklistItemCommand(id, itemId, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("{id:guid}/checklist/reorder")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> ReorderChecklistItems(Guid id, [FromBody] ReorderChecklistItemsRequest request, CancellationToken cancellationToken)
    {
        var command = new ReorderChecklistItemsCommand(id, request.OrderedItemIds);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("{id:guid}/reminder")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> SetReminder(Guid id, [FromBody] SetReminderRequest request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new SetReminderCommand(id, request.ReminderAt, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{id:guid}/reminder")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> RemoveReminder(Guid id, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var command = new RemoveReminderCommand(id, userId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpGet]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> ListTasks(
        [FromQuery] Guid? organizationId,
        [FromQuery] Guid? teamId,
        [FromQuery] Guid? assigneeId,
        [FromQuery] TaskStatusEnum? status,
        [FromQuery] TaskPriorityEnum? priority,
        [FromQuery] string? search,
        [FromQuery] DateTime? dueDateFrom,
        [FromQuery] DateTime? dueDateTo,
        [FromQuery] TaskSortBy sortBy = TaskSortBy.CreatedAt,
        [FromQuery] SortOrder sortOrder = SortOrder.Descending,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new ListTasksQuery(
            organizationId,
            teamId,
            assigneeId,
            status,
            priority,
            search,
            dueDateFrom,
            dueDateTo,
            sortBy,
            sortOrder,
            pageNumber > 0 ? pageNumber : 1,
            pageSize > 0 ? pageSize : 10);
        
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("my")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> ListMyTasks(
        [FromServices] ICurrentUserService currentUserService,
        [FromQuery] TaskStatusEnum? status,
        [FromQuery] TaskSortBy sortBy = TaskSortBy.CreatedAt,
        [FromQuery] SortOrder sortOrder = SortOrder.Descending,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (currentUserService.UserId is not { } userId)
            return ResultExtensions.ToProblemDetails(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var query = new ListTasksQuery(
            OrganizationId: null,
            TeamId: null,
            AssigneeId: userId,
            Status: status,
            Priority: null,
            Search: null,
            DueDateFrom: null,
            DueDateTo: null,
            SortBy: sortBy,
            SortOrder: sortOrder,
            PageNumber: pageNumber > 0 ? pageNumber : 1,
            PageSize: pageSize > 0 ? pageSize : 10);
        
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("search")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> SearchTasks(
        [FromQuery] SearchTasksRequest request,
        CancellationToken cancellationToken)
    {
        var query = new SearchTasksQuery(
            request.OrganizationId,
            request.TeamId,
            request.AssigneeId,
            request.Status,
            request.Priority,
            request.DueDateFrom,
            request.DueDateTo,
            request.SearchTerm,
            request.PageNumber > 0 ? request.PageNumber : 1,
            request.PageSize > 0 ? request.PageSize : 20);

        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("overdue")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetOverdueTasks(
        [FromQuery] Guid organizationId,
        [FromQuery] Guid? teamId,
        [FromQuery] Guid? assigneeId,
        CancellationToken cancellationToken)
    {
        var query = new GetOverdueTasksQuery(organizationId, teamId, assigneeId);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(Ok);
    }

    [HttpGet("statistics")]
    [Authorize(Policy = Permissions.TaskRead)]
        public async Task<IActionResult> GetTaskStatistics(
            [FromQuery] Guid organizationId,
            [FromQuery] Guid? teamId,
            CancellationToken cancellationToken)
        {
            var query = new GetTaskStatisticsQuery(organizationId, teamId);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpGet("{id:guid}/history")]
        [Authorize(Policy = Permissions.TaskRead)]
        public async Task<IActionResult> GetTaskHistory(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTaskHistoryQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpPost("{id:guid}/duplicate")]
        [Authorize(Policy = Permissions.TaskCreate)]
        public async Task<IActionResult> DuplicateTask(Guid id, CancellationToken cancellationToken)
        {
            var command = new DuplicateTaskCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(value => CreatedAtAction(nameof(GetTaskDetails), new { id = value }, value));
        }

        [HttpPut("{id:guid}/unassign")]
        [Authorize(Policy = Permissions.TaskAssign)]
        public async Task<IActionResult> UnassignTask(Guid id, CancellationToken cancellationToken)
        {
            var command = new UnassignTaskCommand(id);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

        [HttpGet("{id:guid}/attachments")]
        [Authorize(Policy = Permissions.TaskRead)]
        public async Task<IActionResult> GetTaskAttachments(Guid id, CancellationToken cancellationToken)
        {
            var query = new GetTaskAttachmentsQuery(id);
            var result = await _sender.Send(query, cancellationToken);

            return result.ToActionResult(Ok);
        }

        [HttpPost("{id:guid}/attachments")]
        [Authorize(Policy = Permissions.TaskUpdate)]
        public async Task<IActionResult> AddTaskAttachment(
            Guid id,
            [FromBody] AddTaskAttachmentRequest request,
            CancellationToken cancellationToken)
        {
            var command = new AddTaskAttachmentCommand(id, request.FileId);
            var result = await _sender.Send(command, cancellationToken);

            return result.ToActionResult(NoContent());
        }

    [HttpPost("{id:guid}/labels")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> AddLabel(Guid id, [FromBody] AddLabelRequest request, CancellationToken cancellationToken)
    {
        var command = new AddLabelCommand(id, request.Name, request.Color);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(value => CreatedAtAction(nameof(GetTaskDetails), new { id }, new { labelId = value }));
    }

    [HttpGet("{id:guid}/labels")]
    [Authorize(Policy = Permissions.TaskRead)]
    public async Task<IActionResult> GetLabels(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetTaskDetailsQuery(id);
        var result = await _sender.Send(query, cancellationToken);

        return result.ToActionResult(dto => Ok(dto.Labels));
    }

    [HttpDelete("{id:guid}/labels/{labelId:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> RemoveLabel(Guid id, Guid labelId, CancellationToken cancellationToken)
    {
        var command = new RemoveLabelCommand(id, labelId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("bulk/status")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var command = new BulkUpdateTaskStatusCommand(request.TaskIds, request.NewStatus);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPut("bulk/assign")]
    [Authorize(Policy = Permissions.TaskAssign)]
    public async Task<IActionResult> BulkAssign([FromBody] BulkAssignTaskRequest request, CancellationToken cancellationToken)
    {
        var command = new BulkAssignTaskCommand(request.TaskIds, request.AssigneeId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpPost("bulk/cancel")]
    [Authorize(Policy = Permissions.TaskDelete)]
    public async Task<IActionResult> BulkCancel([FromBody] BulkCancelTasksRequest request, CancellationToken cancellationToken)
    {
        var command = new BulkCancelTasksCommand(request.TaskIds);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("bulk")]
    [Authorize(Policy = Permissions.TaskDelete)]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteTasksRequest request, CancellationToken cancellationToken)
    {
        var command = new BulkDeleteTasksCommand(request.TaskIds);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    /// <summary>
    /// POST alias for bulk delete to avoid DELETE+body being stripped by intermediate proxies (AWS ALB, Nginx, etc.).
    /// </summary>
    [HttpPost("bulk/delete")]
    [Authorize(Policy = Permissions.TaskDelete)]
    public Task<IActionResult> BulkDeletePost([FromBody] BulkDeleteTasksRequest request, CancellationToken cancellationToken)
        => BulkDelete(request, cancellationToken);

    [HttpPost("{taskId:guid}/blockers")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> AddBlocker(Guid taskId, [FromBody] AddTaskBlockerRequest request, CancellationToken cancellationToken)
    {
        var command = new AddTaskBlockerCommand(taskId, request.BlockerTaskId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }

    [HttpDelete("{taskId:guid}/blockers/{blockerTaskId:guid}")]
    [Authorize(Policy = Permissions.TaskUpdate)]
    public async Task<IActionResult> RemoveBlocker(Guid taskId, Guid blockerTaskId, CancellationToken cancellationToken)
    {
        var command = new RemoveTaskBlockerCommand(taskId, blockerTaskId);
        var result = await _sender.Send(command, cancellationToken);

        return result.ToActionResult(NoContent());
    }
}

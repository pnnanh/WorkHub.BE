using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Interfaces;
using Tasks.Domain.Aggregates;
using Tasks.Domain.Repositories;

namespace Tasks.Application.Commands.AddComment;

internal sealed class AddCommentCommandHandler : ICommandHandler<AddCommentCommand, Result>
{
    private readonly ITaskRepository _taskRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public AddCommentCommandHandler(
        ITaskRepository taskRepository,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AddCommentCommand request, CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdAsync(
            TaskId.From(request.TaskId),
            cancellationToken);

        if (task is null)
            return Result.Failure(Error.NotFound("Task.NotFound", "Task not found"));

        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var commentResult = task.AddComment(currentUserId, request.Content);
        if (commentResult.IsFailure)
            return commentResult;

        await _taskRepository.UpdateAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

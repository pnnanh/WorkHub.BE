using FluentValidation;

namespace Tasks.Application.Commands.AssignTask;

public sealed class AssignTaskCommandValidator : AbstractValidator<AssignTaskCommand>
{
    public AssignTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required");

        RuleFor(x => x.AssigneeId)
            .NotEmpty().WithMessage("Assignee ID is required");
    }
}

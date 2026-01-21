using FluentValidation;

namespace Tasks.Application.Commands.DeleteChecklistItem;

public sealed class DeleteChecklistItemCommandValidator : AbstractValidator<DeleteChecklistItemCommand>
{
    public DeleteChecklistItemCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.ChecklistItemId)
            .NotEmpty()
            .WithMessage("Checklist item ID is required");
    }
}

using FluentValidation;

namespace Tasks.Application.Commands.ToggleChecklistItem;

public sealed class ToggleChecklistItemCommandValidator : AbstractValidator<ToggleChecklistItemCommand>
{
    public ToggleChecklistItemCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.ChecklistItemId)
            .NotEmpty()
            .WithMessage("Checklist item ID is required");
    }
}

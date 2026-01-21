using FluentValidation;

namespace Tasks.Application.Commands.AddChecklistItem;

public sealed class AddChecklistItemCommandValidator : AbstractValidator<AddChecklistItemCommand>
{
    public AddChecklistItemCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.Description)
            .NotEmpty()
            .WithMessage("Checklist item description is required")
            .MaximumLength(500)
            .WithMessage("Checklist item cannot exceed 500 characters");
    }
}

using FluentValidation;

namespace Tasks.Application.Commands.RemoveReminder;

public sealed class RemoveReminderCommandValidator : AbstractValidator<RemoveReminderCommand>
{
    public RemoveReminderCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");
    }
}

using FluentValidation;

namespace Tasks.Application.Commands.SetReminder;

public sealed class SetReminderCommandValidator : AbstractValidator<SetReminderCommand>
{
    public SetReminderCommandValidator()
    {
        RuleFor(c => c.TaskId)
            .NotEmpty()
            .WithMessage("Task ID is required");

        RuleFor(c => c.ReminderAt)
            .NotEmpty()
            .WithMessage("Reminder time is required")
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Reminder time must be in the future");
    }
}

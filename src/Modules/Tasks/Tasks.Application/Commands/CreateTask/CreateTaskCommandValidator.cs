using FluentValidation;
using SharedKernel.Validation;

namespace Tasks.Application.Commands.CreateTask;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .RuleForRequiredGuid("Organization ID");

        RuleFor(x => x.Title)
            .RuleForTitle("Task title");

        RuleFor(x => x.Description)
            .RuleForOptionalDescription();

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("Invalid priority");

        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(DateTime.UtcNow).WithMessage("Due date must be in the future")
            .When(x => x.DueDate.HasValue);
    }
}

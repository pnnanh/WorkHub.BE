using FluentValidation;
using SharedKernel.Validation;

namespace Tasks.Application.Commands.UpdateTask;

public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .RuleForRequiredGuid("Task ID");

        RuleFor(x => x.Title)
            .RuleForTitle("Task title");

        RuleFor(x => x.Description)
            .RuleForOptionalDescription();

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("Invalid priority");
    }
}

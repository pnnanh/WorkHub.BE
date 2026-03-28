using FluentValidation;
using SharedKernel.Validation;

namespace AuditLog.Application.Commands.LogAction;

public sealed class LogActionCommandValidator : AbstractValidator<LogActionCommand>
{
    public LogActionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .RuleForGuidId("User ID");

        RuleFor(x => x.UserEmail)
            .RuleForEmail();

        RuleFor(x => x.Action)
            .IsInEnum().WithMessage("Invalid audit action");

        RuleFor(x => x.EntityType)
            .NotEmpty().WithMessage("Entity type is required")
            .MaximumLength(100).WithMessage("Entity type cannot exceed 100 characters");

        RuleFor(x => x.EntityId)
            .RuleForGuidId("Entity ID");
    }
}

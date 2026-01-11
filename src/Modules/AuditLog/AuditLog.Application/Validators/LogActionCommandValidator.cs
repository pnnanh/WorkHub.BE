using AuditLog.Application.Commands;
using FluentValidation;

namespace AuditLog.Application.Validators;

public sealed class LogActionCommandValidator : AbstractValidator<LogActionCommand>
{
    public LogActionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.UserEmail)
            .NotEmpty().WithMessage("User email is required")
            .EmailAddress().WithMessage("Invalid email format");

        RuleFor(x => x.Action)
            .IsInEnum().WithMessage("Invalid audit action");

        RuleFor(x => x.EntityType)
            .NotEmpty().WithMessage("Entity type is required")
            .MaximumLength(100).WithMessage("Entity type cannot exceed 100 characters");

        RuleFor(x => x.EntityId)
            .NotEmpty().WithMessage("Entity ID is required");
    }
}

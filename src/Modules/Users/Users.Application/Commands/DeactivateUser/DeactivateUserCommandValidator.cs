using FluentValidation;

namespace Users.Application.Commands.DeactivateUser;

public class DeactivateUserCommandValidator : AbstractValidator<DeactivateUserCommand>
{
    public DeactivateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Deactivation reason is required")
            .MaximumLength(500).WithMessage("Reason cannot exceed 500 characters");
    }
}

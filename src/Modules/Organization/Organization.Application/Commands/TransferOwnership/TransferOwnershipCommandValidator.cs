using FluentValidation;

namespace Organization.Application.Commands.TransferOwnership;

public sealed class TransferOwnershipCommandValidator : AbstractValidator<TransferOwnershipCommand>
{
    public TransferOwnershipCommandValidator()
    {
        RuleFor(c => c.OrganizationId)
            .NotEmpty()
            .WithMessage("Organization ID is required");

        RuleFor(c => c.NewOwnerId)
            .NotEmpty()
            .WithMessage("New owner ID is required");
    }
}

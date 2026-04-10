using FluentValidation;
using SharedKernel.Domain.Enums;

namespace Organization.Application.Commands.BulkInviteMembers;

public sealed class BulkInviteMembersCommandValidator : AbstractValidator<BulkInviteMembersCommand>
{
    public BulkInviteMembersCommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty().WithMessage("Organization ID is required");

        RuleFor(x => x.EmailAddresses)
            .NotNull().WithMessage("Email list is required")
            .Must(emails => emails is { Count: > 0 }).WithMessage("At least one email is required")
            .Must(emails => emails!.Count <= 100).WithMessage("Cannot invite more than 100 emails at once");

        RuleForEach(x => x.EmailAddresses)
            .NotEmpty().WithMessage("Email cannot be empty")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(256).WithMessage("Email must not exceed 256 characters");

        RuleFor(x => x.Role)
            .Must(role => Enum.TryParse<OrganizationMemberRole>(role, true, out _))
            .WithMessage("Invalid role specified");
    }
}

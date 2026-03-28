using FluentValidation;
using SharedKernel.Validation;

namespace Teams.Application.Commands.CreateTeam;

public sealed class CreateTeamCommandValidator : AbstractValidator<CreateTeamCommand>
{
    public CreateTeamCommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .RuleForGuidId("Organization ID");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Team name is required")
            .MinimumLength(2).WithMessage("Team name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Team name cannot exceed 100 characters");

        RuleFor(x => x.Description)
            .RuleForDescription(500);
    }
}

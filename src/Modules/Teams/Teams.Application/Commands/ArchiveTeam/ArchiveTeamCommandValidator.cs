using FluentValidation;

namespace Teams.Application.Commands.ArchiveTeam;

public sealed class ArchiveTeamCommandValidator : AbstractValidator<ArchiveTeamCommand>
{
    public ArchiveTeamCommandValidator()
    {
        RuleFor(x => x.TeamId)
            .NotEmpty().WithMessage("Team ID is required");
    }
}

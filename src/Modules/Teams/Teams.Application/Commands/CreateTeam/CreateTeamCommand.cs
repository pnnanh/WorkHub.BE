using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.CreateTeam;

public sealed record CreateTeamCommand(
    Guid OrganizationId,
    string Name,
    string? Description,
    Guid? LeadId = null) : ICommand<Result<Guid>>, IRequiresOrganizationContext;

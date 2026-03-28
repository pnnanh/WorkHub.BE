using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.UpdateOrganization;

public sealed record UpdateOrganizationCommand(
    Guid OrganizationId,
    string Name,
    string? Description,
    string? Industry,
    string? LogoUrl) : ICommand<Result>;

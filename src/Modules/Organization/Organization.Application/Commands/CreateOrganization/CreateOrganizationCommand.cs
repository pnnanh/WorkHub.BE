using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.CreateOrganization;

public sealed record CreateOrganizationCommand(
    string Name,
    string? Description,
    string? Industry,
    string? LogoUrl) : ICommand<Result<Guid>>;

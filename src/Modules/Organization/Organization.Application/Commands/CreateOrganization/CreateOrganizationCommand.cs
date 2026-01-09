using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.CreateOrganization;

public sealed record CreateOrganizationCommand(
    string Name,
    string? Description,
    string? Industry,
    string? LogoUrl) : ICommand<Result<Guid>>;

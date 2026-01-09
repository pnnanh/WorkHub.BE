using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.ArchiveOrganization;

public sealed record ArchiveOrganizationCommand(Guid OrganizationId) : ICommand<Result>;

using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.ArchiveOrganization;

public sealed record ArchiveOrganizationCommand(Guid OrganizationId) : ICommand<Result>;

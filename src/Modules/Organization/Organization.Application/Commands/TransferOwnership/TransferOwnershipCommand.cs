using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Commands.TransferOwnership;

public sealed record TransferOwnershipCommand(
    Guid OrganizationId,
    Guid NewOwnerId) : ICommand<Result>;

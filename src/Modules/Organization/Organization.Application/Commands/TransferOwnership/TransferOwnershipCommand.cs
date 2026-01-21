using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Commands.TransferOwnership;

public sealed record TransferOwnershipCommand(
    Guid OrganizationId,
    Guid NewOwnerId) : ICommand<Result>;

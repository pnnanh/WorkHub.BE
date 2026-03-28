using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Teams.Application.Commands.TransferLead;

public sealed record TransferLeadCommand(
    Guid TeamId,
    Guid NewLeadId) : ICommand<Result>;

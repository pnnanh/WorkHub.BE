using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace Calendar.Application.Commands.MarkLeave;

public sealed record MarkLeaveCommand(
    DateTime StartDate,
    DateTime EndDate,
    LeaveType LeaveType) : ICommand<Result<Guid>>;

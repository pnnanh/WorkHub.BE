using System;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Request;

public sealed record MarkLeaveRequest(
    DateTime StartDate,
    DateTime EndDate,
    LeaveType LeaveType);

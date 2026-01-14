using System;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Requests;

public sealed record MarkLeaveRequest(
    DateTime StartDate,
    DateTime EndDate,
    LeaveType LeaveType);

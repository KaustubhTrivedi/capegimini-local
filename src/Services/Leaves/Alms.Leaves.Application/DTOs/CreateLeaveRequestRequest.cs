namespace Alms.Leaves.Application.DTOs;

public sealed record CreateLeaveRequestRequest(Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate);

namespace Alms.Leaves.Application.LeaveRequests;

public sealed record LeaveRequestDto(Guid Id, Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate, string Status);

public sealed record CreateLeaveRequestRequest(Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate);

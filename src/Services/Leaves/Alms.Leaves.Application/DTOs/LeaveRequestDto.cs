namespace Alms.Leaves.Application.DTOs;

public sealed record LeaveRequestDto(Guid Id, Guid EmployeeId, string LeaveType, DateOnly StartDate, DateOnly EndDate, string Status);

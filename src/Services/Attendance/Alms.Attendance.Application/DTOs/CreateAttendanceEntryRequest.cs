namespace Alms.Attendance.Application.DTOs;

public sealed record CreateAttendanceEntryRequest(Guid EmployeeId, string ProjectCode, DateOnly Date, decimal Hours);

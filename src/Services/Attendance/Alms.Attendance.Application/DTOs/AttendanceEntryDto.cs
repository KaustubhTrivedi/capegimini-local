namespace Alms.Attendance.Application.DTOs;

public sealed record AttendanceEntryDto(Guid Id, Guid EmployeeId, string ProjectCode, DateOnly Date, decimal Hours, string Status);

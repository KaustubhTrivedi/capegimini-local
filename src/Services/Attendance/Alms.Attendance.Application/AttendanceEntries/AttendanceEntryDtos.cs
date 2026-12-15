namespace Alms.Attendance.Application.AttendanceEntries;

public sealed record AttendanceEntryDto(Guid Id, Guid EmployeeId, string ProjectCode, DateOnly Date, decimal Hours, string Status);

public sealed record CreateAttendanceEntryRequest(Guid EmployeeId, string ProjectCode, DateOnly Date, decimal Hours);

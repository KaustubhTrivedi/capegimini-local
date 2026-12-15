namespace Alms.Attendance.Application.DTOs;

/// <summary>Body of POST and PUT /api/attendance. The employee comes from the caller's token, never the body.</summary>
public sealed record SaveAttendanceEntryRequest(string ProjectCode, DateOnly Date, decimal Hours);

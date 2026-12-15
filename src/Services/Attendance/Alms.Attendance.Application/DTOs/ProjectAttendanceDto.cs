namespace Alms.Attendance.Application.DTOs;

/// <summary>
/// Attendance on one project code between <c>From</c> and <c>To</c> (inclusive). <c>TotalHours</c> counts
/// pending and approved entries; <c>ApprovedHours</c> only approved ones. Rejected entries are listed but not counted.
/// </summary>
public sealed record ProjectAttendanceDto(
    string ProjectCode,
    string Period,
    DateOnly From,
    DateOnly To,
    IReadOnlyList<AttendanceEntryDto> Entries,
    IReadOnlyList<EmployeeHoursDto> Totals,
    decimal TotalHours,
    decimal ApprovedHours);

namespace Alms.Attendance.Application.DTOs;

/// <summary>One employee's hours in a project attendance report (pending + approved, and approved only).</summary>
public sealed record EmployeeHoursDto(Guid EmployeeId, decimal TotalHours, decimal ApprovedHours);

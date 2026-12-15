namespace Alms.Attendance.Application.DTOs;

/// <summary>An assignment as returned by the Projects service.</summary>
public sealed record ProjectAssignmentDto(Guid ProjectId, string ProjectCode, string ProjectName, Guid EmployeeId);

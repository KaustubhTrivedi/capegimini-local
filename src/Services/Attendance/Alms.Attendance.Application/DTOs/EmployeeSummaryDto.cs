namespace Alms.Attendance.Application.DTOs;

/// <summary>The fields of an Employees service record that Attendance uses.</summary>
public sealed record EmployeeSummaryDto(Guid Id, string EmployeeCode, string FirstName, string LastName, Guid? ManagerId);

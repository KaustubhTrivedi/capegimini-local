namespace Alms.Employees.Application.DTOs;

public sealed record EmployeeDto(Guid Id, string EmployeeCode, string FirstName, string LastName, string Email, string Grade, Guid? ManagerId);

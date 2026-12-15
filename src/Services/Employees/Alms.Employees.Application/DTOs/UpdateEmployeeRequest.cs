namespace Alms.Employees.Application.DTOs;

public sealed record UpdateEmployeeRequest(string EmployeeCode, string FirstName, string LastName, string Email, string Grade, Guid? ManagerId);

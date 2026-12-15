namespace Alms.Employees.Application.DTOs;

public sealed record CreateEmployeeRequest(string EmployeeCode, string FirstName, string LastName, string Email, string Grade, Guid? ManagerId);

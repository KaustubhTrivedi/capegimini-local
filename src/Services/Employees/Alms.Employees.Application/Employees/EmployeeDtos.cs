namespace Alms.Employees.Application.Employees;

public sealed record EmployeeDto(Guid Id, string EmployeeCode, string FirstName, string LastName, string Email, string Grade, Guid? ManagerId);

public sealed record CreateEmployeeRequest(string EmployeeCode, string FirstName, string LastName, string Email, string Grade, Guid? ManagerId);

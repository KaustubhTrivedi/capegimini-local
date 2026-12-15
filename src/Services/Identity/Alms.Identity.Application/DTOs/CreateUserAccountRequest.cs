namespace Alms.Identity.Application.DTOs;

public sealed record CreateUserAccountRequest(string UserName, string Email, string Role, string Password, Guid? EmployeeId);

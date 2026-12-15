namespace Alms.Identity.Application.DTOs;

public sealed record UpdateUserAccountRequest(string Email, string Role, Guid? EmployeeId, string? Password);

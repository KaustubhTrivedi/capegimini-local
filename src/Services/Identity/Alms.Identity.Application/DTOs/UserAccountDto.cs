namespace Alms.Identity.Application.DTOs;

public sealed record UserAccountDto(Guid Id, string UserName, string Email, string Role, Guid? EmployeeId);

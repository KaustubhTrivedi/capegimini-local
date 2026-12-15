namespace Alms.Identity.Application.UserAccounts;

public sealed record UserAccountDto(Guid Id, string UserName, string Email, string Role, Guid? EmployeeId);
public sealed record CreateUserAccountRequest(string UserName, string Email, string Role, string Password, Guid? EmployeeId);
public sealed record UpdateUserAccountRequest(string Email, string Role, Guid? EmployeeId, string? Password);
public sealed record LoginRequest(string UserName, string Password);

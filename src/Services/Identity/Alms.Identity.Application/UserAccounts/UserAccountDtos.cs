namespace Alms.Identity.Application.UserAccounts;

public sealed record UserAccountDto(Guid Id, string UserName, string Email, string Role);

public sealed record CreateUserAccountRequest(string UserName, string Email, string Role);

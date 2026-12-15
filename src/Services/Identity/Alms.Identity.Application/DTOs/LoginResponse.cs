namespace Alms.Identity.Application.DTOs;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, UserAccountDto User);

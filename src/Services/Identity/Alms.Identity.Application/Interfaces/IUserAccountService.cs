using Alms.Identity.Application.DTOs;

namespace Alms.Identity.Application.Interfaces;

public interface IUserAccountService
{
    Task<IReadOnlyList<UserAccountDto>> ListAsync(CancellationToken ct);
    Task<UserAccountDto> GetAsync(Guid id, CancellationToken ct);
    Task<UserAccountDto> CreateAsync(CreateUserAccountRequest request, CancellationToken ct);
    Task<UserAccountDto> UpdateAsync(Guid id, UpdateUserAccountRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Returns the account when the username and password match, otherwise null.</summary>
    Task<UserAccountDto?> AuthenticateAsync(LoginRequest request, CancellationToken ct);
}

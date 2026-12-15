using Microsoft.AspNetCore.Identity;
using Alms.SharedKernel;
using Alms.Identity.Application.DTOs;
using Alms.Identity.Application.Interfaces;
using Alms.Identity.Domain.Entities;

namespace Alms.Identity.Application.Services;

public sealed class UserAccountService(IRepository<UserAccount> repository, IPasswordHasher<UserAccount> hasher) : IUserAccountService
{
    public async Task<IReadOnlyList<UserAccountDto>> ListAsync(CancellationToken ct)
    {
        var items = await repository.ListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<UserAccountDto> GetAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException(nameof(UserAccount), id);
        return ToDto(entity);
    }

    public async Task<UserAccountDto> CreateAsync(CreateUserAccountRequest request, CancellationToken ct)
    {
        var entity = UserAccount.Create(request.UserName, request.Email, request.Role, request.EmployeeId);
        SetPassword(entity, request.Password);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static UserAccountDto ToDto(UserAccount entity) => new(entity.Id, entity.UserName, entity.Email, entity.Role, entity.EmployeeId);

    public async Task<UserAccountDto> UpdateAsync(Guid id, UpdateUserAccountRequest request, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(UserAccount), id);
        entity.Update(request.Email, request.Role, request.EmployeeId);
        if (request.Password != null) SetPassword(entity, request.Password);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(UserAccount), id);
        repository.Remove(entity);
        await repository.SaveChangesAsync(ct);
    }

    private void SetPassword(UserAccount account, string password)
    {
        if (string.IsNullOrWhiteSpace(password)) throw new DomainException("A password is required.");
        account.SetPasswordHash(hasher.HashPassword(account, password));
    }

    public async Task<UserAccountDto?> AuthenticateAsync(LoginRequest request, CancellationToken ct)
    {
        var name = request.UserName.Trim();
        var account = await repository.FindAsync(x => x.UserName == name, ct);
        if (account?.PasswordHash is not { } hash) return null;
        var result = hasher.VerifyHashedPassword(account, hash, request.Password);
        if (result == PasswordVerificationResult.Failed) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            SetPassword(account, request.Password);
            await repository.SaveChangesAsync(ct);
        }
        return ToDto(account);
    }
}

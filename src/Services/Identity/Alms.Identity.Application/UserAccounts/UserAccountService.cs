using Alms.SharedKernel;
using Alms.Identity.Domain;

namespace Alms.Identity.Application.UserAccounts;

public sealed class UserAccountService(IRepository<UserAccount> repository)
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
        var entity = UserAccount.Create(request.UserName, request.Email, request.Role);
        await repository.AddAsync(entity, ct);
        await repository.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static UserAccountDto ToDto(UserAccount entity) => new(entity.Id, entity.UserName, entity.Email, entity.Role);
}

using System.Linq.Expressions;
using Alms.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Alms.ServiceDefaults.Persistence;

/// <summary>Generic EF Core repository. Services register it per entity against their own DbContext.</summary>
public class EfRepository<T>(DbContext db) : IRepository<T> where T : Entity
{
    public async Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default) =>
        await db.Set<T>().AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
        await db.Set<T>().AsNoTracking().Where(predicate).ToListAsync(ct);

    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Set<T>().FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) =>
        db.Set<T>().AnyAsync(x => x.Id == id, ct);

    public void Remove(T entity) => db.Set<T>().Remove(entity);

    public Task<T?> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct)
        => db.Set<T>().FirstOrDefaultAsync(predicate, ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await db.Set<T>().AddAsync(entity, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

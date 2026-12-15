using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Domain.Entities;
using Alms.Leaves.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Alms.Leaves.Infrastructure.Repositories;

internal sealed class LeaveBalanceRepository(LeavesDbContext db) : ILeaveBalanceRepository
{
    public Task<LeaveBalance?> GetAsync(Guid employeeId, CancellationToken ct) =>
        db.LeaveBalances.FirstOrDefaultAsync(b => b.EmployeeId == employeeId, ct);

    public void Add(LeaveBalance balance) => db.LeaveBalances.Add(balance);

    public Task<bool> HasCreditAsync(Guid employeeId, int year, int month, CancellationToken ct) =>
        db.LeaveCredits.AnyAsync(c => c.EmployeeId == employeeId && c.Year == year && c.Month == month, ct);

    public async Task<decimal> CreditedDaysAsync(Guid employeeId, int year, CancellationToken ct) =>
        await db.LeaveCredits.Where(c => c.EmployeeId == employeeId && c.Year == year).SumAsync(c => (decimal?)c.Days, ct) ?? 0;

    public void AddCredit(LeaveCredit credit) => db.LeaveCredits.Add(credit);

    public async Task<CreditSaveResult> TrySaveCreditAsync(CancellationToken ct)
    {
        try
        {
            // One SaveChanges is one transaction: the ledger row and the balance change commit together.
            await db.SaveChangesAsync(ct);
            return CreditSaveResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return CreditSaveResult.Conflict;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return CreditSaveResult.Duplicate;
        }
    }
}

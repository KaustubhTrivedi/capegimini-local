using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Application.Interfaces;

public enum CreditSaveResult
{
    Saved,
    /// <summary>A unique index rejected the write: another run credited or opened the balance first.</summary>
    Duplicate,
    /// <summary>The balance changed since it was read.</summary>
    Conflict,
}

public interface ILeaveBalanceRepository
{
    /// <summary>Tracked, for changes. Null when the employee was never credited.</summary>
    Task<LeaveBalance?> GetAsync(Guid employeeId, CancellationToken ct);
    void Add(LeaveBalance balance);
    Task<bool> HasCreditAsync(Guid employeeId, int year, int month, CancellationToken ct);
    Task<decimal> CreditedDaysAsync(Guid employeeId, int year, CancellationToken ct);
    void AddCredit(LeaveCredit credit);
    /// <summary>Saves a credit and its balance change in one transaction. On failure the changes are discarded.</summary>
    Task<CreditSaveResult> TrySaveCreditAsync(CancellationToken ct);
}

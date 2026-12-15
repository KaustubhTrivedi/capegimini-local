using Alms.Leaves.Domain.Entities;

namespace Alms.Leaves.Application.Interfaces;

public interface ILeaveRequestRepository
{
    /// <summary>Tracked, for changes.</summary>
    Task<LeaveRequest?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<LeaveRequest>> ListByEmployeeAsync(Guid employeeId, CancellationToken ct);
    /// <summary>Pending requests of the given employees, or of everyone when <paramref name="employeeIds"/> is null.</summary>
    Task<IReadOnlyList<LeaveRequest>> ListPendingAsync(IReadOnlyCollection<Guid>? employeeIds, CancellationToken ct);
    /// <summary>True when a Pending or Approved request of the employee overlaps <paramref name="from"/>..<paramref name="to"/>.</summary>
    Task<bool> HasActiveOverlapAsync(Guid employeeId, DateOnly from, DateOnly to, Guid? exceptId, CancellationToken ct);
    /// <summary>Working days in the employee's Pending requests.</summary>
    Task<int> PendingDaysAsync(Guid employeeId, Guid? exceptId, CancellationToken ct);
    /// <summary>Approved requests of the employee that overlap <paramref name="from"/>..<paramref name="to"/>.</summary>
    Task<IReadOnlyList<LeaveRequest>> ListApprovedOverlappingAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct);
    void Add(LeaveRequest request);
    /// <summary>Saves all changes of this unit of work (requests and balances share it).</summary>
    Task SaveChangesAsync(CancellationToken ct);
}

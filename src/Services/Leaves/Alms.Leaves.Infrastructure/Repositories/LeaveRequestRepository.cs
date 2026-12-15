using Alms.Leaves.Application.Interfaces;
using Alms.Leaves.Domain.Entities;
using Alms.Leaves.Infrastructure.Data;
using Alms.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Alms.Leaves.Infrastructure.Repositories;

internal sealed class LeaveRequestRepository(LeavesDbContext db) : ILeaveRequestRepository
{
    public Task<LeaveRequest?> GetAsync(Guid id, CancellationToken ct) =>
        db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<LeaveRequest>> ListByEmployeeAsync(Guid employeeId, CancellationToken ct) =>
        await db.LeaveRequests.AsNoTracking().Where(r => r.EmployeeId == employeeId).ToListAsync(ct);

    public async Task<IReadOnlyList<LeaveRequest>> ListPendingAsync(IReadOnlyCollection<Guid>? employeeIds, CancellationToken ct)
    {
        var query = db.LeaveRequests.AsNoTracking().Where(r => r.Status == LeaveStatus.Pending);
        if (employeeIds is not null) query = query.Where(r => employeeIds.Contains(r.EmployeeId));
        return await query.ToListAsync(ct);
    }

    public Task<bool> HasActiveOverlapAsync(Guid employeeId, DateOnly from, DateOnly to, Guid? exceptId, CancellationToken ct) =>
        db.LeaveRequests.AnyAsync(r => r.EmployeeId == employeeId
            && (r.Status == LeaveStatus.Pending || r.Status == LeaveStatus.Approved)
            && r.StartDate <= to && r.EndDate >= from
            && (exceptId == null || r.Id != exceptId), ct);

    public async Task<int> PendingDaysAsync(Guid employeeId, Guid? exceptId, CancellationToken ct) =>
        await db.LeaveRequests
            .Where(r => r.EmployeeId == employeeId && r.Status == LeaveStatus.Pending && (exceptId == null || r.Id != exceptId))
            .SumAsync(r => (int?)r.Days, ct) ?? 0;

    public async Task<IReadOnlyList<LeaveRequest>> ListApprovedOverlappingAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await db.LeaveRequests.AsNoTracking()
            .Where(r => r.EmployeeId == employeeId && r.Status == LeaveStatus.Approved && r.StartDate <= to && r.EndDate >= from)
            .ToListAsync(ct);

    public void Add(LeaveRequest request) => db.LeaveRequests.Add(request);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("Someone else changed this leave request or balance at the same time. Reload and try again.");
        }
    }
}

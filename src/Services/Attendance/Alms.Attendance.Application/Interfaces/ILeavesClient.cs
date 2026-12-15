namespace Alms.Attendance.Application.Interfaces;

/// <summary>Leaves service.</summary>
public interface ILeavesClient
{
    /// <summary>
    /// GET api/leaves/check?employeeId=&amp;date=yyyy-MM-dd: true when a Pending or Approved leave covers the date.
    /// Failures throw; callers must treat them as "unknown".
    /// </summary>
    Task<bool> HasLeaveAsync(Guid employeeId, DateOnly date, CancellationToken ct);
}

using Alms.Attendance.Application.Interfaces;

namespace Alms.Attendance.Application.Services;

/// <summary>
/// The auto-approval rule: an entry is approved on save when (1) the employee is assigned to a project with
/// that code and (2) the Leaves service reports no Pending or Approved leave on that date. Anything else,
/// including a failed or unavailable Projects or Leaves call, leaves the entry Pending for a reviewer.
/// </summary>
public sealed class AutoApprovalPolicy(IProjectsClient projects, ILeavesClient leaves) : IAutoApprovalPolicy
{
    public async Task<bool> CanAutoApproveAsync(Guid employeeId, string projectCode, DateOnly date, CancellationToken ct)
    {
        try
        {
            var assignments = await projects.GetAssignmentsAsync(employeeId, ct);
            if (!assignments.Any(a => string.Equals(a.ProjectCode, projectCode, StringComparison.OrdinalIgnoreCase)))
                return false;

            return !await leaves.HasLeaveAsync(employeeId, date, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // The clients log the failure. A check we could not make never approves and never fails the save.
            return false;
        }
    }
}

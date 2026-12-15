namespace Alms.Attendance.Application.Interfaces;

public interface IAutoApprovalPolicy
{
    /// <summary>
    /// True when the employee is assigned to the project code and has no leave on the date.
    /// Never throws for downstream failures: if either check cannot be made the answer is false (entry stays Pending).
    /// </summary>
    Task<bool> CanAutoApproveAsync(Guid employeeId, string projectCode, DateOnly date, CancellationToken ct);
}

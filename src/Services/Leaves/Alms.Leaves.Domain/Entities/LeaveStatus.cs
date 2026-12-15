namespace Alms.Leaves.Domain.Entities;

/// <summary>Lifecycle of a leave request. Stored as its name.</summary>
public enum LeaveStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled,
}

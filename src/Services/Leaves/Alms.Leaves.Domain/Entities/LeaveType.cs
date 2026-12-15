namespace Alms.Leaves.Domain.Entities;

/// <summary>Kind of leave. Every type draws on the same balance. Stored as its name.</summary>
public enum LeaveType
{
    Casual,
    Sick,
    Earned,
}

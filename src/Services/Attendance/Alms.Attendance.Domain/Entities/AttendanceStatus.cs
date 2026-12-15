namespace Alms.Attendance.Domain.Entities;

/// <summary>Review state of an attendance entry. Stored as a string column.</summary>
public enum AttendanceStatus
{
    Pending,
    Approved,
    Rejected,
}

namespace Alms.Attendance.Application.DTOs;

/// <summary>
/// One attendance entry. <c>Status</c> is Pending, Approved or Rejected; <c>AutoApproved</c> is true when the
/// auto-approval rule approved it (no reviewer).
/// </summary>
public sealed record AttendanceEntryDto(
    Guid Id,
    Guid EmployeeId,
    string ProjectCode,
    DateOnly Date,
    decimal Hours,
    string Status,
    bool AutoApproved,
    Guid? ReviewedBy,
    DateTimeOffset? ReviewedAt,
    string? ReviewComment,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

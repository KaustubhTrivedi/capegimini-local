namespace Alms.Leaves.Application.DTOs;

/// <summary>A leave request. <see cref="EmployeeName"/> is filled in on review lists only.</summary>
public sealed record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string? EmployeeName,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    int Days,
    string Reason,
    string Status,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    string? ReviewComment,
    DateTime CreatedAt,
    DateTime UpdatedAt);

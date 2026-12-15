namespace Alms.Leaves.Application.DTOs;

/// <param name="Days">Working days of the whole request.</param>
/// <param name="DaysInRange">Working days of the request inside the summary range.</param>
public sealed record LeaveSummaryItemDto(
    Guid Id,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    int Days,
    int DaysInRange,
    string Reason,
    string? ReviewedBy,
    DateTime? ReviewedAt);

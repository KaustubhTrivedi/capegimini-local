namespace Alms.Leaves.Application.DTOs;

/// <summary>Approved leave of one employee that overlaps <see cref="From"/>..<see cref="To"/>.</summary>
/// <param name="TotalDays">Working days of approved leave inside the range.</param>
public sealed record LeaveSummaryDto(
    Guid EmployeeId,
    string? EmployeeName,
    DateOnly From,
    DateOnly To,
    int TotalDays,
    IReadOnlyDictionary<string, int> DaysByType,
    IReadOnlyList<LeaveSummaryItemDto> Leaves);

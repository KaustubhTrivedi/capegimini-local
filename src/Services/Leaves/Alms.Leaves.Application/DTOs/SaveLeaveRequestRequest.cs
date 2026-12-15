namespace Alms.Leaves.Application.DTOs;

/// <summary>Body of POST /api/leaves and PUT /api/leaves/{id}. The employee comes from the caller's token.</summary>
/// <param name="LeaveType">Casual, Sick or Earned (case-insensitive).</param>
public sealed record SaveLeaveRequestRequest(string? LeaveType, DateOnly StartDate, DateOnly EndDate, string? Reason);

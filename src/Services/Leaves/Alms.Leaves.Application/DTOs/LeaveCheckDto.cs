namespace Alms.Leaves.Application.DTOs;

/// <summary>Response of GET /api/leaves/check (contract used by the Attendance service).</summary>
public sealed record LeaveCheckDto(bool HasLeave);

namespace Alms.Attendance.Application.DTOs;

/// <summary>Body of approve (comment optional) and reject (comment required).</summary>
public sealed record ReviewAttendanceRequest(string? Comment);

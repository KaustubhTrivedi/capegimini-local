namespace Alms.Leaves.Application.DTOs;

/// <summary>Body of approve and reject. A comment is required to reject.</summary>
public sealed record ReviewLeaveRequest(string? Comment);

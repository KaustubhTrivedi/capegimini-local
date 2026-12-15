namespace Alms.Attendance.Application.Exceptions;

/// <summary>The caller may not act on this resource. The Attendance API maps it to HTTP 403.</summary>
public sealed class ForbiddenException(string message) : Exception(message);

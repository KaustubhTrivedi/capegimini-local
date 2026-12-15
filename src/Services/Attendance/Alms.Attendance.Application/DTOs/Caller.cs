namespace Alms.Attendance.Application.DTOs;

/// <summary>
/// Who is calling, taken from the access token by the controller.
/// <c>UserId</c> is the login id (<c>sub</c>); <c>EmployeeId</c> is null for logins without an employee.
/// </summary>
public sealed record Caller(Guid UserId, Guid? EmployeeId, bool IsAdmin)
{
    /// <summary>The id stored as the reviewer: the employee id, or the login id for an admin without one.</summary>
    public Guid ReviewerId => EmployeeId ?? UserId;
}

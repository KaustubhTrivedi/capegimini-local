namespace Alms.Leaves.Application.DTOs;

/// <summary>The signed-in caller, taken from the access token by the controller.</summary>
/// <param name="EmployeeId">The token's employeeId claim; null for logins without an employee.</param>
/// <param name="UserName">Shown as the reviewer on approved and rejected requests.</param>
public sealed record LeaveActor(Guid? EmployeeId, string UserName, bool IsAdmin);

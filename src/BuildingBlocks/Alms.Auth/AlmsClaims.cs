using System.Security.Claims;

namespace Alms.Auth;

/// <summary>Claim types in ALMS access tokens (inbound claim mapping is off, so these are the raw JWT names).</summary>
public static class AlmsClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Role = "role";

    /// <summary>The caller's employee id. Present only when the login is linked to an employee.</summary>
    public const string EmployeeId = "employeeId";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>The <c>employeeId</c> claim, or null when the login has no employee.</summary>
    public static Guid? GetEmployeeId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AlmsClaims.EmployeeId), out var id) ? id : null;

    public static bool IsAdminOrSystem(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.Admin) || user.IsInRole(Roles.System);
}

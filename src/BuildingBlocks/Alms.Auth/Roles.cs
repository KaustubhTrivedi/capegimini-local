namespace Alms.Auth;

/// <summary>Role names carried in the JWT <c>role</c> claim.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    /// <summary>
    /// Service-to-service calls with no user behind them (background jobs). Never assigned to a login.
    /// </summary>
    public const string System = "System";

    /// <summary>For <c>[Authorize(Roles = Roles.AdminOrSystem)]</c>.</summary>
    public const string AdminOrSystem = Admin + "," + System;
}

namespace Alms.Leaves.Application.DTOs;

/// <summary>An employee as returned by the Employees service.</summary>
public sealed record EmployeeDto(Guid Id, string EmployeeCode, string FirstName, string LastName, string Email, string? Grade, Guid? ManagerId)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}

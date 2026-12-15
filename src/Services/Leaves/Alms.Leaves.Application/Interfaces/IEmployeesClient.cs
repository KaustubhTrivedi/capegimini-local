using Alms.Leaves.Application.DTOs;

namespace Alms.Leaves.Application.Interfaces;

/// <summary>REST client for the Employees service.</summary>
public interface IEmployeesClient
{
    Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct);
    /// <summary>Null when the employee does not exist.</summary>
    Task<EmployeeDto?> GetAsync(Guid id, CancellationToken ct);
    /// <summary>Direct reports of <paramref name="managerId"/>.</summary>
    Task<IReadOnlyList<EmployeeDto>> ListReportsAsync(Guid managerId, CancellationToken ct);
}

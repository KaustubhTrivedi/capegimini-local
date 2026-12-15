using Alms.Attendance.Application.DTOs;

namespace Alms.Attendance.Application.Interfaces;

/// <summary>Employees service. Failures throw (HttpRequestException or a Polly rejection), which the API maps to 503.</summary>
public interface IEmployeesClient
{
    /// <summary>GET api/employees/{managerId}/reports (the caller's own id, or any id for Admin/System).</summary>
    Task<IReadOnlyList<EmployeeSummaryDto>> GetReportsAsync(Guid managerId, CancellationToken ct);

    /// <summary>GET api/employees/{id}; null when the employee does not exist.</summary>
    Task<EmployeeSummaryDto?> GetAsync(Guid id, CancellationToken ct);
}

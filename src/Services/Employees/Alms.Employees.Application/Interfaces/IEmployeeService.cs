using Alms.Employees.Application.DTOs;

namespace Alms.Employees.Application.Interfaces;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> ListAsync(CancellationToken ct);
    Task<EmployeeDto> GetAsync(Guid id, CancellationToken ct);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken ct);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Employees whose ManagerId is <paramref name="managerId"/> (empty when none or unknown).</summary>
    Task<IReadOnlyList<EmployeeDto>> ListReportsAsync(Guid managerId, CancellationToken ct);
}

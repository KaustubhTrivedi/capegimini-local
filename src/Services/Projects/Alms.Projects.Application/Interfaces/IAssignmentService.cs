using Alms.Projects.Application.DTOs;

namespace Alms.Projects.Application.Interfaces;

public interface IAssignmentService
{
    Task<IReadOnlyList<AssignmentDto>> ListByEmployeeAsync(Guid employeeId, CancellationToken ct);
    Task<IReadOnlyList<AssignmentDto>> ListByProjectAsync(Guid projectId, CancellationToken ct);
    Task<AssignmentDto> AssignAsync(Guid projectId, AssignEmployeeRequest request, CancellationToken ct);
    Task UnassignAsync(Guid projectId, Guid employeeId, CancellationToken ct);
}

using Alms.Projects.Application.DTOs;
using Alms.Projects.Domain.Entities;

namespace Alms.Projects.Application.Interfaces;

/// <summary>Project assignments have a composite key and no Entity base, so they get their own repository.</summary>
public interface IAssignmentRepository
{
    Task<IReadOnlyList<AssignmentDto>> ListAsync(Guid? projectId, Guid? employeeId, CancellationToken ct);
    Task<ProjectAssignment?> FindAsync(Guid projectId, Guid employeeId, CancellationToken ct);
    void Add(ProjectAssignment assignment);
    void Remove(ProjectAssignment assignment);
    Task SaveChangesAsync(CancellationToken ct);
}

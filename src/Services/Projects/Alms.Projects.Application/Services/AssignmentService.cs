using Alms.Projects.Application.DTOs;
using Alms.Projects.Application.Interfaces;
using Alms.Projects.Domain.Entities;
using Alms.SharedKernel;

namespace Alms.Projects.Application.Services;

public sealed class AssignmentService(IAssignmentRepository assignments, IRepository<Project> projects) : IAssignmentService
{
    public Task<IReadOnlyList<AssignmentDto>> ListByEmployeeAsync(Guid employeeId, CancellationToken ct)
        => assignments.ListAsync(projectId: null, employeeId, ct);

    public async Task<IReadOnlyList<AssignmentDto>> ListByProjectAsync(Guid projectId, CancellationToken ct)
    {
        await RequireProject(projectId, ct);
        return await assignments.ListAsync(projectId, employeeId: null, ct);
    }

    public async Task<AssignmentDto> AssignAsync(Guid projectId, AssignEmployeeRequest request, CancellationToken ct)
    {
        if (request.EmployeeId == Guid.Empty) throw new DomainException("Select an employee.");
        var project = await RequireProject(projectId, ct);
        assignments.Add(new ProjectAssignment { ProjectId = projectId, EmployeeId = request.EmployeeId });
        await assignments.SaveChangesAsync(ct);
        return new AssignmentDto(project.Id, project.Code, project.Name, request.EmployeeId);
    }

    public async Task UnassignAsync(Guid projectId, Guid employeeId, CancellationToken ct)
    {
        var assignment = await assignments.FindAsync(projectId, employeeId, ct)
            ?? throw new NotFoundException(nameof(ProjectAssignment), employeeId);
        assignments.Remove(assignment);
        await assignments.SaveChangesAsync(ct);
    }

    private async Task<Project> RequireProject(Guid id, CancellationToken ct)
        => await projects.GetByIdAsync(id, ct) ?? throw new NotFoundException(nameof(Project), id);
}

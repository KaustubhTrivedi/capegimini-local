using Alms.Projects.Application.DTOs;
using Alms.Projects.Application.Interfaces;
using Alms.Projects.Domain.Entities;
using Alms.Projects.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Alms.Projects.Infrastructure.Repositories;

internal sealed class AssignmentRepository(ProjectsDbContext db) : IAssignmentRepository
{
    public async Task<IReadOnlyList<AssignmentDto>> ListAsync(Guid? projectId, Guid? employeeId, CancellationToken ct)
    {
        var query = db.Assignments.AsNoTracking();
        if (projectId is { } p) query = query.Where(a => a.ProjectId == p);
        if (employeeId is { } e) query = query.Where(a => a.EmployeeId == e);
        return await query
            .Join(db.Projects, a => a.ProjectId, p => p.Id,
                (a, p) => new AssignmentDto(p.Id, p.Code, p.Name, a.EmployeeId))
            .OrderBy(x => x.ProjectCode)
            .ToListAsync(ct);
    }

    public Task<ProjectAssignment?> FindAsync(Guid projectId, Guid employeeId, CancellationToken ct)
        => db.Assignments.FirstOrDefaultAsync(a => a.ProjectId == projectId && a.EmployeeId == employeeId, ct);

    public void Add(ProjectAssignment assignment) => db.Assignments.Add(assignment);

    public void Remove(ProjectAssignment assignment) => db.Assignments.Remove(assignment);

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}

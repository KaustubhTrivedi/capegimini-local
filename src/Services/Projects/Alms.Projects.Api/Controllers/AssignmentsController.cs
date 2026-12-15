using Alms.Projects.Domain;
using Alms.Projects.Infrastructure.Persistence;
using Alms.SharedKernel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Alms.Projects.Api.Controllers;

public sealed record AssignRequest(Guid EmployeeId);

[ApiController]
[Route("api/projects")]
public sealed class AssignmentsController(ProjectsDbContext db) : ControllerBase
{
    [HttpGet("assignments")]
    public Task<List<ProjectAssignment>> ByEmployee([FromQuery] Guid employeeId, CancellationToken ct)
        => db.Assignments.AsNoTracking().Where(a => a.EmployeeId == employeeId).ToListAsync(ct);

    [HttpGet("{id:guid}/assignments")]
    public async Task<List<ProjectAssignment>> ByProject(Guid id, CancellationToken ct)
    {
        await RequireProject(id, ct);
        return await db.Assignments.AsNoTracking().Where(a => a.ProjectId == id).ToListAsync(ct);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:guid}/assignments")]
    public async Task<IActionResult> Assign(Guid id, AssignRequest request, CancellationToken ct)
    {
        if (request.EmployeeId == Guid.Empty) throw new DomainException("Select an employee.");
        await RequireProject(id, ct);
        var assignment = new ProjectAssignment { ProjectId = id, EmployeeId = request.EmployeeId };
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(ByProject), new { id }, assignment);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}/assignments/{employeeId:guid}")]
    public async Task<IActionResult> Unassign(Guid id, Guid employeeId, CancellationToken ct)
    {
        var assignment = await db.Assignments.FindAsync([id, employeeId], ct)
            ?? throw new NotFoundException(nameof(ProjectAssignment), employeeId);
        db.Assignments.Remove(assignment);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task RequireProject(Guid id, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, ct))
            throw new NotFoundException(nameof(Project), id);
    }
}

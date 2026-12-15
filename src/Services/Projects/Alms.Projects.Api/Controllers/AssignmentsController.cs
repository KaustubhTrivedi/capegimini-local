using Alms.Auth;
using Alms.Projects.Application.DTOs;
using Alms.Projects.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Alms.Projects.Api.Controllers;

/// <summary>
/// Reads are open to every authenticated caller, including role System (background jobs in
/// Attendance and Leaves). Writes are Admin only.
/// </summary>
[ApiController]
[Route("api/projects")]
public sealed class AssignmentsController(IAssignmentService service) : ControllerBase
{
    [HttpGet("assignments")]
    public Task<IReadOnlyList<AssignmentDto>> ByEmployee([FromQuery] Guid employeeId, CancellationToken ct)
        => service.ListByEmployeeAsync(employeeId, ct);

    [HttpGet("{id:guid}/assignments")]
    public Task<IReadOnlyList<AssignmentDto>> ByProject(Guid id, CancellationToken ct)
        => service.ListByProjectAsync(id, ct);

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/assignments")]
    public async Task<ActionResult<AssignmentDto>> Assign(Guid id, AssignEmployeeRequest request, CancellationToken ct)
    {
        var assignment = await service.AssignAsync(id, request, ct);
        return CreatedAtAction(nameof(ByProject), new { id }, assignment);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:guid}/assignments/{employeeId:guid}")]
    public async Task<IActionResult> Unassign(Guid id, Guid employeeId, CancellationToken ct)
    {
        await service.UnassignAsync(id, employeeId, ct);
        return NoContent();
    }
}
